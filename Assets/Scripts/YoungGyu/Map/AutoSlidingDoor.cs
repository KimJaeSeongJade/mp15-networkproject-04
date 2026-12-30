using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;

namespace SciFiMap
{
    /// <summary>
    /// 사람이 가까이 오면 좌우로 열리고, 떠나면 닫히는 문.
    /// 문짝을 가운데(닫힌 위치)에 두고 쓴다. 네트워크 플레이어, CharacterController, Player 태그가 붙은 콜라이더에 반응한다.
    /// 각 클라이언트가 캐릭터 위치를 보고 스스로 여닫으므로 따로 동기화하지 않는다.
    /// </summary>
    public class AutoSlidingDoor : MonoBehaviour
    {
        public Transform leafA;
        public Transform leafB;
        [Tooltip("leafA가 열리는 방향과 거리(로컬). leafB는 반대쪽으로 열린다.")]
        public Vector3 openOffset = new Vector3(0, 0, -0.78f);

        [Header("감지")]
        [Min(0.5f)] public float width = 2f;
        [Tooltip("문 앞뒤로 감지하는 거리(m)")]
        [Min(0.5f)] public float depth = 1.4f;
        public LayerMask layers = ~0;
        public string playerTag = "Player";

        [Header("움직임")]
        [Min(0.05f)] public float openTime = 0.2f;
        [Min(0.05f)] public float closeTime = 0.35f;
        [Min(0)] public float closeDelay = 0.3f;

        [Header("이벤트 (효과음 연결용)")]
        public UnityEvent onOpen;
        public UnityEvent onClose;

        /// <summary>0이면 닫힘, 1이면 완전히 열림.</summary>
        public float Openness { get; private set; }
        public bool IsOpening { get; private set; }

        static readonly Collider[] hits = new Collider[64];
        float lastSeen = float.NegativeInfinity;
        float clock;

        void Update() => Step(Time.deltaTime);

        public void Step(float dt)
        {
            clock += dt;
            if (SomeoneNear()) lastSeen = clock;
            bool open = clock - lastSeen <= closeDelay;
            if (open != IsOpening)
            {
                IsOpening = open;
                (open ? onOpen : onClose)?.Invoke();
            }

            float target = open ? 1 : 0;
            if (Openness == target) return;
            Openness = Mathf.MoveTowards(Openness, target, dt / (open ? openTime : closeTime));
            var offset = openOffset * Mathf.SmoothStep(0, 1, Openness);
            leafA.localPosition = offset;
            leafB.localPosition = -offset;
        }

        void Sensor(out Vector3 center, out Vector3 half, out Quaternion rotation)
        {
            rotation = transform.rotation * Quaternion.LookRotation(openOffset);
            center = transform.position + transform.up * 1.1f;
            half = new Vector3(depth, 1f, width * 0.5f);
        }

        bool SomeoneNear()
        {
            Sensor(out var center, out var half, out var rotation);
            int n = Physics.OverlapBoxNonAlloc(center, half, hits, rotation, layers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = hits[i];
                if (c is CharacterController || c.CompareTag(playerTag)) return true;

                var body = c.attachedRigidbody;
                if (!body) continue;
                if (body.CompareTag(playerTag)) return true;
                if (body.TryGetComponent(out NetworkObject player) && player.IsPlayerObject) return true;
            }
            return false;
        }

        void OnDrawGizmosSelected()
        {
            if (openOffset == Vector3.zero) return;
            Sensor(out var center, out var half, out var rotation);
            Gizmos.color = Color.cyan;
            Gizmos.matrix = Matrix4x4.TRS(center, rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, half * 2);
        }
    }
}
