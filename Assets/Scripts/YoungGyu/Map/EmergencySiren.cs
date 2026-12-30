using System.Collections.Generic;
using UnityEngine;

namespace SciFiMap
{
    /// <summary>
    /// 긴급 미션용 빨간 사이렌. 평소에는 꺼져 있다.
    /// 전체: EmergencySiren.SetAll(true) / 한 방만: EmergencySiren.SetRoom("R3_Power", true)
    /// 멀티플레이에서는 모든 클라이언트에서 같은 함수를 불러야 한다.
    /// </summary>
    public class EmergencySiren : MonoBehaviour
    {
        [Tooltip("방 이름. 예: R3_Power, S08_Armory")]
        public string roomId;

        [Header("연결")]
        public Transform beam;
        public Light[] lights;
        public Renderer lamp;
        public int lampMaterialIndex;
        [Tooltip("비워 두면 소리 없이 불빛만 돈다.")]
        public AudioSource sound;

        [Header("튜닝")]
        [Min(0.1f)] public float secondsPerTurn = 1.2f;
        [ColorUsage(false, true)] public Color lampOnColor = new Color(8f, 0.25f, 0.15f);

        public bool IsOn { get; private set; }

        static readonly List<EmergencySiren> all = new List<EmergencySiren>();
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;

        public static void SetAll(bool on)
        {
            foreach (var s in all) s.Set(on);
        }

        /// <summary>해당 방의 사이렌만 켜거나 끈다. 그런 방이 없으면 false.</summary>
        public static bool SetRoom(string roomId, bool on)
        {
            bool found = false;
            foreach (var s in all)
                if (s.roomId == roomId) { s.Set(on); found = true; }
            if (!found) Debug.LogWarning($"사이렌이 없는 방 이름: {roomId}");
            return found;
        }

        public void Set(bool on)
        {
            IsOn = on;
            foreach (var l in lights) if (l) l.enabled = on;
            if (lamp)
            {
                block ??= new MaterialPropertyBlock();
                block.SetColor(EmissionColor, on ? lampOnColor : Color.black);
                lamp.SetPropertyBlock(block, lampMaterialIndex);
            }
            if (!sound || !sound.clip) return;
            if (on && !sound.isPlaying) sound.Play();
            else if (!on) sound.Stop();
        }

        void OnEnable()
        {
            all.Add(this);
            Set(false);
        }

        void OnDisable()
        {
            all.Remove(this);
            Set(false);
        }

        void Update()
        {
            if (IsOn && beam) beam.Rotate(0, 360f / secondsPerTurn * Time.deltaTime, 0, Space.World);
        }

        [ContextMenu("테스트/이 방 켜기")] void TestOn() => Set(true);
        [ContextMenu("테스트/이 방 끄기")] void TestOff() => Set(false);
        [ContextMenu("테스트/전체 켜기")] void TestAllOn() => SetAll(true);
        [ContextMenu("테스트/전체 끄기")] void TestAllOff() => SetAll(false);
    }
}
