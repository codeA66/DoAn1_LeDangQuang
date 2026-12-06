using LuHanh.Core;
using LuHanh.Player;
using UnityEngine;

namespace LuHanh.Level
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class SecretShardCache : MonoBehaviour
    {
        [SerializeField] string cacheId;
        [SerializeField, Min(1)] int amount = 20;
        [SerializeField] GameObject reward;

        Collider2D trigger;

        void Awake()
        {
            trigger = GetComponent<Collider2D>();
            if (SaveGame.Data.claimedShardCaches?.Contains(cacheId) == true)
                HideReward();
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!trigger.enabled || other.isTrigger || !other.CompareTag("Player")) return;

            HideReward();
            (SaveGame.Data.claimedShardCaches ??= new()).Add(cacheId);
            ShardWallet.Add(amount);
            Sfx.Play(SfxId.ShardPickup);
            SaveGame.Save();
        }

        void HideReward()
        {
            trigger.enabled = false;
            if (reward) reward.SetActive(false);
        }
    }
}
