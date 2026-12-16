using UnityEngine;

namespace Sorrows.Ballistics
{
    public class BounceBehavior : IBulletBehavior
    {
        private int _maxBounces;
        private int _currentBounces = 0;
        private readonly float _speedMul;   // 每反彈一次速度乘多少（1＝不變）
        private readonly float _speedCap;   // 最快＝出生速度 × 這個
        private float _baseSpeed;

        public BounceBehavior(int maxBounces, float speedMul = 1f, float speedCap = 2f)
        {
            _maxBounces = maxBounces;
            _speedMul = speedMul > 0f ? speedMul : 1f;
            _speedCap = speedCap > 0f ? speedCap : 1f;
        }

        public void OnSpawn(BulletInstance instance) { _baseSpeed = instance.Velocity.magnitude; }
        public void OnProcessMovement(BulletInstance instance, ref Vector2 velocity, ref Vector2 position, float deltaTime) { }

        public bool OnHit(BulletInstance instance, RaycastHit2D hit, ref Vector2 velocity)
        {
            // 命中目標在 NonBounceLayers 內則不反彈，交由銷毀流程處理
            int hitLayer = hit.collider.gameObject.layer;
            if (((1 << hitLayer) & instance.NonBounceLayers) != 0)
            {
                return false;
            }

            if (_currentBounces < _maxBounces)
            {
                _currentBounces++;
                velocity = Vector2.Reflect(velocity, hit.normal);
                // 越撞越快（太歲彈，2026-12-16）：乘倍率、上限＝出生速度 × cap。倍率 1 時完全不動（舊行為）。
                if (_speedMul != 1f && _baseSpeed > 0.0001f)
                {
                    float sp = Mathf.Min(velocity.magnitude * _speedMul, _baseSpeed * _speedCap);
                    velocity = velocity.normalized * sp;
                }
                // ⚠ 用 hit.centroid（碰到牆那一刻「圓心」的位置），不是 hit.point（牆面上的接觸點）。
                //   CircleCast 的 point 在牆面上；把圓心放到牆面上＝整顆子彈往牆裡陷一個判定半徑。
                //   小子彈（半徑 0.1）看不出來，血火咒（半徑 0.8）一反彈就整顆鑽進牆裡、看起來像被牆吃掉（2026-10-11）。
                instance.transform.position = hit.centroid + hit.normal * 0.01f;
                instance.RaiseBounced(hit);
                return true; 
            }
            return false;
        }
    }
}