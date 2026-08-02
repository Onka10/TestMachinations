using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// アイテムの共通ルールを定義するインターフェース
/// </summary>
public interface IItem
{
    string Name { get; }
    void Use(Player user, GameSimulation sim);
}

/// <summary>
/// キノコアイテムの実装（自身を加速させる）
/// </summary>
public class MushroomItem : IItem
{
    public string Name => "キノコ";

    public void Use(Player user, GameSimulation sim)
    {
        user.ApplyBoost(90);
    }
}

/// <summary>
/// 赤コウラの実装：自分の1つ上の順位のプレイヤーを攻撃して停止させる
/// </summary>
public class RedShellItem : IItem
{
    public string Name => "赤コウラ";

    public void Use(Player user, GameSimulation sim)
    {
        // ターゲットは自分の1つ上の順位
        int targetRank = user.CurrentRank - 1;

        if (targetRank >= 1)
        {
            // シミュレーション側から、ターゲットのプレイヤー本体を取得する
            Player target = sim.GetPlayerByRank(targetRank);
            
            if (target != null && !target.IsFinished)
            {
                Debug.Log($"<color=red>[赤コウラ命中] {user.Name} が {target.Name} ({targetRank}位) を撃墜！</color>");
                // ターゲットを60ステップ（約1秒）停止させる
                target.GetHit(60);
            }
        }
        else
        {
            Debug.Log($"<color=gray>[赤コウラ不発] {user.Name} の前には誰もいません！</color>");
        }
    }
}

/// <summary>
/// プレイヤーの走行状態やパラメーターのみを管理するクラス
/// </summary>
public class Player
{
    public string Name;
    public float Skill;
    public double TotalUnit;
    public int CurrentRank; // 【追加】今自分が何位かを知るための変数
    public List<int> LapSteps = new List<int>();
    
    // 全5ラップ（目標値到達）で終了
    public bool IsFinished => LapSteps.Count >= 5;

    private double nextLapThreshold;
    private double lapDistance;
    
    // --- アイテムチェック用の変数 ---
    private double lastItemCheckUnit = 0;        // 前回アイテム抽選をした時のユニット数
    private const double ItemInterval = 46080.0; // 抽選が行われる間隔
    
    // --- プレイヤーの状態（ステータス）管理変数 ---
    private int boostRemainingSteps = 0;         // 加速効果の残りステップ数
    private const float BoostMultiplier = 2f;    // 加速倍率
    private int crashRemainingSteps = 0;         // 被弾して動けない残りステップ数

    public Player(string name, float skill, double targetValue)
    {
        Name = name;
        Skill = skill;
        TotalUnit = 0;
        lapDistance = targetValue / 5.0;
        nextLapThreshold = lapDistance;
    }

    // ==========================================
    // 外部（アイテムなど）から状態を変化させてもらう窓口
    // ==========================================

    /// <summary>
    /// 加速（キノコなど）の効果を適用する
    /// </summary>
    public void ApplyBoost(int durationSteps)
    {
        boostRemainingSteps = durationSteps;
        Debug.Log($"<color=cyan>[効果適用] {Name} が加速状態になりました（残り {durationSteps} 歩）</color>");
    }

    /// <summary>
    /// 被弾・クラッシュ（コウラやサンダーなど）の効果を適用する
    /// </summary>
    public void GetHit(int durationSteps)
    {
        if (IsFinished) return;

        crashRemainingSteps = durationSteps;
        
        // 初代マカ仕様：被弾したら現在の加速（キノコ効果）は消滅する
        boostRemainingSteps = 0; 

        Debug.Log($"<color=orange>[状態異常] {Name} がクラッシュしました（残り {durationSteps} 歩停止）</color>");
    }

    // ==========================================
    // メインの走行ループ処理
    // ==========================================

    public void AddUnit(int currentStep, int rank, GameSimulation simulation)
    {
        if (IsFinished) return;

        CurrentRank = rank; // 【追加】毎ステップ自分の順位を記憶する

        // 1. クラッシュ状態の判定
        if (crashRemainingSteps > 0)
        {
            crashRemainingSteps--;
            // 動けないので、このステップの移動や抽選はすべてスキップして次のステップへ
            return; 
        }

        // 2. アイテム効果（加速）の適用
        float currentMultiplier = 1.0f;
        if (boostRemainingSteps > 0)
        {
            currentMultiplier = BoostMultiplier;
            boostRemainingSteps--; // 効果時間を1ステップ消費
        }

        // 3. ユニット加算（スキル × アイテム倍率）
        double gain = 128.0 * (Skill / 100.0) * currentMultiplier;
        TotalUnit += gain;

        // 4. ラップ（ゴール）判定
        while (TotalUnit >= nextLapThreshold && LapSteps.Count < 5)
        {
            LapSteps.Add(currentStep);
            nextLapThreshold += lapDistance;
        }

        // 5. アイテム抽選チェック（ItemIntervalごとに実行）
        if (TotalUnit - lastItemCheckUnit >= ItemInterval)
        {
            ExecuteItemLottery(currentStep, rank, simulation);
            lastItemCheckUnit += ItemInterval;
        }
    }

    /// <summary>
    /// アイテム抽選ロジック
    /// </summary>
    private void ExecuteItemLottery(int currentStep, int rank, GameSimulation simulation)
    {
        float winChance = 0f;

        // 順位別の当選確率設定
        switch (rank)
        {
            case 1: winChance = 0.0f; break; 
            case 2: winChance = 0.1f; break; 
            case 3: winChance = 0.2f; break; 
            case 4: winChance = 0.3f; break; 
            case 5: winChance = 0.4f; break; 
            case 6: winChance = 0.5f; break; 
            case 7: winChance = 0.6f; break; 
            case 8: winChance = 0.7f; break; 
            default: winChance = 0.5f; break;
        }

        // 抽選実行
        if (Random.value < winChance)
        {
            IItem drawnItem;

            // 【追加】50%の確率でキノコ、50%の確率で赤コウラにする
            if (Random.value < 0.5f)
            {
                drawnItem = new MushroomItem();
            }
            else
            {
                drawnItem = new RedShellItem();
            }
            
            Debug.Log($"<color=green>[Item Get] {Name} ({rank}位) が {drawnItem.Name} を獲得！</color>");
            drawnItem.Use(this, simulation);
        }
    }

    public int GetFinishStep()
    {
        return LapSteps.Count > 0 ? LapSteps[LapSteps.Count - 1] : 0;
    }
}