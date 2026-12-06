using LuHanh.Combat;
using LuHanh.Core;
using UnityEngine;

namespace LuHanh.Level
{
    /// <summary>A cracked section of terrain which stays open once discovered.</summary>
    public sealed class SecretPassageWall : MonoBehaviour, IDamageable
    {
        [SerializeField] string passageId;
        [SerializeField, Min(1)] int hitsToOpen = 2;
        [SerializeField] Collider2D solid;
        [SerializeField] Collider2D strikeTarget;
        [SerializeField] GameObject facade;
        [SerializeField] GameObject widenedCrack;
        [SerializeField] ParticleSystem debris;

        int remainingHits;
        bool open;

        void Awake()
        {
            remainingHits = Mathf.Max(1, hitsToOpen);
            if (SaveGame.Data.openedSecretPassages?.Contains(passageId) == true)
                Open();
        }

        public void TakeHit(HitInfo hit)
        {
            if (open || hit.damage <= 0) return;

            if (--remainingHits > 0)
            {
                if (widenedCrack) widenedCrack.SetActive(true);
                if (debris) debris.Emit(6);
                Sfx.Play(SfxId.WallCollapse, 0.25f);
                return;
            }

            Open();
            if (debris) debris.Emit(22);
            Sfx.Play(SfxId.WallCollapse, 0.55f);
            (SaveGame.Data.openedSecretPassages ??= new()).Add(passageId);
            SaveGame.Save();
        }

        void Open()
        {
            open = true;
            if (solid) solid.enabled = false;
            if (strikeTarget) strikeTarget.enabled = false;
            if (facade) facade.SetActive(false);
        }
    }
}
