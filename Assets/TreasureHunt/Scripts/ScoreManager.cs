using System;
using UnityEngine;

namespace TreasureHunt
{
    /// <summary>Очки и прогресс: монета +10, кристалл +25, звезда +50, бонус за победу +100.</summary>
    public class ScoreManager : MonoBehaviour
    {
        public int goal = 10;
        public int completionBonus = 100;

        public int Score { get; private set; }
        public int Collected { get; private set; }
        public int Coins { get; private set; }
        public int Crystals { get; private set; }
        public int Stars { get; private set; }
        public bool BonusAwarded { get; private set; }
        public bool GoalReached => Collected >= goal;

        /// <summary>счёт, собрано, начислено за последнее действие</summary>
        public event Action<int, int, int> Changed;

        public static int PointsFor(CollectibleType t) => t switch
        {
            CollectibleType.Coin => 10,
            CollectibleType.Crystal => 25,
            CollectibleType.Star => 50,
            _ => 0
        };

        public void ResetScore()
        {
            Score = Collected = Coins = Crystals = Stars = 0;
            BonusAwarded = false;
            Changed?.Invoke(Score, Collected, 0);
        }

        public int Add(CollectibleType t)
        {
            int p = PointsFor(t);
            Score += p;
            Collected++;
            if (t == CollectibleType.Coin) Coins++;
            else if (t == CollectibleType.Crystal) Crystals++;
            else Stars++;
            Changed?.Invoke(Score, Collected, p);
            return p;
        }

        public void AwardBonus()
        {
            if (BonusAwarded) return;
            BonusAwarded = true;
            Score += completionBonus;
            Changed?.Invoke(Score, Collected, completionBonus);
        }
    }
}
