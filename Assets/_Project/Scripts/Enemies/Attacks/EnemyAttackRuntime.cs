using UnityEngine;

namespace Project_D.Enemies.Attacks
{
    /// <summary>
    /// Trạng thái runtime cho mỗi slot đòn tấn công trên một EnemyController cụ thể.
    /// Giữ riêng ở từng instance quái để ScriptableObject dùng chung không bị ghi đè dữ liệu.
    /// </summary>
    public struct EnemyAttackRuntime
    {
        public float CooldownRemaining;
        public float WindupElapsed;
        public Vector3 LockedPosition;
        public float LockedAngle;
        public bool IsWindingUp;
        public Project_D.Core.SpriteVfxOneShot ActiveWindupVfx;

        public void Reset()
        {
            if (ActiveWindupVfx != null)
            {
                ActiveWindupVfx.Despawn();
                ActiveWindupVfx = null;
            }
            CooldownRemaining = 0f;
            WindupElapsed = 0f;
            LockedPosition = Vector3.zero;
            LockedAngle = 0f;
            IsWindingUp = false;
        }
    }
}
