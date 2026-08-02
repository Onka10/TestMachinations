using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;

public class GameSimulation : MonoBehaviour
{
    [Header("シミュレーション設定")]
    public double targetValue = 554419.2;
    // インスペクターから8人分のスキルを設定
    public List<float> playerSkills = new List<float> { 100, 95, 90, 85, 80, 75, 70, 65 };

    [Header("CSV出力設定")]
    [Tooltip("何ステップごとにデータを記録するか（グラフの解像度）")]
    public int csvInterval = 600;

    // 【修正】playersをクラス全体の変数にして、どこからでもアクセスできるようにします
    private List<Player> players = new List<Player>();

    void Start()
    {
        RunSimulation();
    }

    void RunSimulation()
    {
        // 1. プレイヤーの初期化
        // 【修正】先頭の「List<Player>」を消して、クラス全体の変数を使う形にします
        players = new List<Player>();
        for (int i = 0; i < playerSkills.Count && i < 8; i++)
        {
            players.Add(new Player($"Player {i + 1}", playerSkills[i], targetValue));
        }

        // 2. CSV用StringBuilderの準備
        StringBuilder unitCsv = new StringBuilder(); // ユニット推移用
        StringBuilder rankCsv = new StringBuilder(); // 順位推移用

        // グラフ化の際、列が固定されている必要があるのでPlayer名でヘッダーを固定
        string header = "Step," + string.Join(",", players.Select(p => p.Name));
        unitCsv.AppendLine(header);
        rankCsv.AppendLine(header);

        int currentStep = 0;
        bool allFinished = false;

        // 0ステップ目の初期状態を記録
        RecordData(unitCsv, rankCsv, 0, players);

        // 3. メインループ
        while (!allFinished)
        {
            currentStep++;

            // 現在の進捗で順位を算出（降順）
            var rankedList = players.OrderByDescending(p => p.TotalUnit).ToList();

            // 各プレイヤーの更新（順位を渡す）
            for (int i = 0; i < rankedList.Count; i++)
            {
                int currentRank = i + 1;
                rankedList[i].AddUnit(currentStep, currentRank, this);
            }

            // 指定間隔ごとにデータをサンプリング
            if (currentStep % csvInterval == 0)
            {
                RecordData(unitCsv, rankCsv, currentStep, players);
            }

            allFinished = players.All(p => p.IsFinished);

            // 無限ループ対策
            if (currentStep > 1000000) break;
        }

        // 最終結果を記録（ゴール地点）
        RecordData(unitCsv, rankCsv, currentStep, players);

        // 4. ファイル保存
        SaveToFile("Simulation_Unit.csv", unitCsv.ToString());
        SaveToFile("Simulation_Rank.csv", rankCsv.ToString());
    }

    // グラフ化に特化したデータ記録メソッド
    void RecordData(StringBuilder unitSb, StringBuilder rankSb, int step, List<Player> players)
    {
        List<string> units = new List<string> { step.ToString() };
        List<string> ranks = new List<string> { step.ToString() };

        // 記録時点での順位リストを確定
        var rankedList = players.OrderByDescending(p => p.TotalUnit).ToList();

        foreach (var p in players)
        {
            // ユニット数：カンマ区切りで追加（目標値で固定）
            double val = p.TotalUnit > targetValue ? targetValue : p.TotalUnit;
            units.Add(val.ToString("F1"));

            // 順位：このプレイヤーがrankedListの何番目にいるか
            int rankNum = rankedList.IndexOf(p) + 1;
            ranks.Add(rankNum.ToString());
        }

        unitSb.AppendLine(string.Join(",", units));
        rankSb.AppendLine(string.Join(",", ranks));
    }

    void SaveToFile(string fileName, string content)
    {
        string path = Path.Combine(Application.dataPath, fileName);
        try
        {
            File.WriteAllText(path, content, Encoding.UTF8);
            Debug.Log($"<color=green>CSV生成完了: {path}</color>");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"ファイル保存エラー ({fileName}): {e.Message}");
        }
    }

    /// <summary>
    /// 指定された順位のプレイヤーオブジェクトを返す（アイテム効果用）
    /// </summary>
    public Player GetPlayerByRank(int targetRank)
    {
        // クラス変数になったので、ここから正しくplayersを参照できるようになりました
        var currentRankedList = players.OrderByDescending(p => p.TotalUnit).ToList();
        
        int index = targetRank - 1;
        if (index >= 0 && index < currentRankedList.Count)
        {
            return currentRankedList[index];
        }
        return null; // 見つからない場合
    }
}