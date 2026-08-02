using UnityEngine;
using UniRx;

public class esa : MonoBehaviour
{
    [SerializeField]
    private IntReactiveProperty iterationCount = new IntReactiveProperty(0);

        [SerializeField] int dots=50;    //餌
        [SerializeField] int fruit=0;    //フルーツ
        [SerializeField] int points=0;   //ポイント

        [SerializeField] int per=100;
        [SerializeField] int monster=0;

        void Start()
    {
        iterationCount
            .Subscribe(x =>
            {
                SpownFruit();
            })
            .AddTo(this);
    }

    bool isEatDots(){
        bool res;

        //判定
        res = Random.Range(0, 100) < per;

        //確率
        per--;

        return res;
    }

    public void EatDots(){
        iterationCount.Value++;

        if(!isEatDots()) return;

        dots--;
        points++;

        //終了判定
        if(dots==0)
            Clear();
    }

    public void EatFruit(){
        iterationCount.Value++;
        
        //0なら無理
        if(fruit<=0)
            return;

        //たべる
        if (Random.value < 0.5f){
            fruit--;
            points=points+5;
        }
    }

    void SpownFruit(){
        //生成
        if (iterationCount.Value % 20 ==0){
            fruit++;
        }
    
        //削除
        if (iterationCount.Value % 5 ==0){
            fruit = Mathf.Max(fruit - 1, 0);
        }
    }

    void SpownMonster(){
        //生成
        if (iterationCount.Value % 5 ==0){
            monster++;
        }

    }

    void Clear(){
        Debug.Log("終わり");
    }

}
