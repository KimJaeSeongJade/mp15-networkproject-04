using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SciFiMap
{
    public enum EscapePhase { Locked, Open, Closing, Sealed, Standoff, ShipArriving, Boarding }

    /// <summary>
    /// 탈출 대기 구역의 진행 순서를 관리한다.
    /// Locked → (메인 미션 전부 완료) Open → (마지막 미션 완료) Closing → Sealed
    /// → (생존자 판정) Standoff 또는 ShipArriving → Boarding
    /// 사망 처리, 승패 판정, 네트워크 동기화는 게임 코드가 이벤트를 받아서 처리한다.
    /// </summary>
    public class EscapeZoneController : MonoBehaviour
    {
        [Header("메인 미션 (모두 완료하면 구역이 열린다)")]
        public string[] requiredMainMissions =
            { "Main1_Maze", "Main2_Lockdown", "Main3_Search", "Main4_Carry", "Main5_Wire", "Main6_Comms" };

        [Header("튜닝")]
        [Min(0)] public float closeDelay = 30f;
        [Min(0.1f)] public float shutterSpeed = 1.5f;
        [Min(0.1f)] public float shipTravelTime = 10f;
        public float shutterOpenHeight = 2.55f;

        [Header("연결")]
        public Transform gateShutter;
        public Transform dockShutter;
        public Transform ship;
        public Transform shipStart;
        public Transform shipDock;
        public BoxCollider zone;
        public Light[] alarmLights;
        public Text[] displays;

        [Header("이벤트")]
        public UnityEvent onZoneOpened;
        public UnityEvent onFinalMissionCompleted;
        [Tooltip("문이 완전히 닫힌 순간. IsInside가 false인 플레이어를 사망 처리한다.")]
        public UnityEvent onSealed;
        [Tooltip("시민과 마피아가 모두 남아 있음. 경고 무전을 재생한다.")]
        public UnityEvent onMafiaRemaining;
        [Tooltip("한쪽 진영만 남음. 우주선 도착 무전을 재생한다.")]
        public UnityEvent onOneSideLeft;
        public UnityEvent onShipDocked;

        public EscapePhase Phase { get; private set; } = EscapePhase.Locked;
        public float TimeLeft { get; private set; }

        readonly HashSet<string> cleared = new HashSet<string>();
        float travel;

        void Awake()
        {
            SetHeight(gateShutter, 0);
            SetHeight(dockShutter, 0);
            ship.position = shipStart.position;
            Refresh();
        }

        /// <summary>메인 미션 하나가 끝날 때마다 호출한다. 목록에 없는 이름이면 false.</summary>
        public bool CompleteMainMission(string id)
        {
            if (System.Array.IndexOf(requiredMainMissions, id) < 0)
            {
                Debug.LogWarning($"메인 미션 목록에 없는 이름: {id}", this);
                return false;
            }
            cleared.Add(id);
            if (cleared.Count >= requiredMainMissions.Length) OpenZone();
            Refresh();
            return true;
        }

        [ContextMenu("테스트/1. 구역 열기")]
        public void OpenZone()
        {
            if (Phase != EscapePhase.Locked) return;
            Phase = EscapePhase.Open;
            Refresh();
            onZoneOpened?.Invoke();
        }

        [ContextMenu("테스트/2. 마지막 미션 완료")]
        public void CompleteFinalMission()
        {
            if (Phase != EscapePhase.Open) return;
            Phase = EscapePhase.Closing;
            TimeLeft = closeDelay;
            Refresh();
            onFinalMissionCompleted?.Invoke();
        }

        /// <summary>문이 닫힌 뒤, 그리고 그 후 사망자가 나올 때마다 구역 안 생존자 수를 알려 준다.</summary>
        public void ReportSurvivors(int citizens, int mafia)
        {
            if (Phase != EscapePhase.Sealed && Phase != EscapePhase.Standoff) return;
            if (citizens <= 0 && mafia <= 0) return;
            if (citizens > 0 && mafia > 0)
            {
                if (Phase == EscapePhase.Standoff) return;
                Phase = EscapePhase.Standoff;
                Refresh();
                onMafiaRemaining?.Invoke();
                return;
            }
            Phase = EscapePhase.ShipArriving;
            travel = 0;
            Refresh();
            onOneSideLeft?.Invoke();
        }

        [ContextMenu("테스트/3-A. 마피아 남음")] void TestMafia() => ReportSurvivors(2, 1);
        [ContextMenu("테스트/3-B. 한쪽만 남음")] void TestClear() => ReportSurvivors(2, 0);

        /// <summary>해당 위치가 탈출 대기 구역 안인지 확인한다.</summary>
        public bool IsInside(Vector3 worldPosition)
        {
            var p = zone.transform.InverseTransformPoint(worldPosition) - zone.center;
            var h = zone.size * 0.5f;
            return Mathf.Abs(p.x) <= h.x && Mathf.Abs(p.y) <= h.y && Mathf.Abs(p.z) <= h.z;
        }

        void Update()
        {
            float step = shutterSpeed * Time.deltaTime;
            bool gateOpen = Phase == EscapePhase.Open || (Phase == EscapePhase.Closing && TimeLeft > 0);
            float gate = Move(gateShutter, gateOpen, step);
            Move(dockShutter, Phase == EscapePhase.Boarding, step);

            if (Phase == EscapePhase.Closing)
            {
                if (TimeLeft > 0)
                {
                    TimeLeft = Mathf.Max(0, TimeLeft - Time.deltaTime);
                    Refresh();
                }
                else if (gate <= 0)
                {
                    Phase = EscapePhase.Sealed;
                    Refresh();
                    onSealed?.Invoke();
                }
            }
            else if (Phase == EscapePhase.ShipArriving)
            {
                travel = Mathf.Min(1, travel + Time.deltaTime / shipTravelTime);
                float t = 1 - (1 - travel) * (1 - travel);
                ship.position = Vector3.Lerp(shipStart.position, shipDock.position, t);
                if (travel >= 1)
                {
                    Phase = EscapePhase.Boarding;
                    Refresh();
                    onShipDocked?.Invoke();
                }
            }

            bool alarm = Phase == EscapePhase.Closing || Phase == EscapePhase.Standoff;
            bool lit = alarm && Mathf.Repeat(Time.time, 1f) < 0.5f;
            foreach (var l in alarmLights) if (l && l.enabled != lit) l.enabled = lit;
        }

        float Move(Transform shutter, bool open, float step)
        {
            float y = Mathf.MoveTowards(shutter.localPosition.y, open ? shutterOpenHeight : 0, step);
            SetHeight(shutter, y);
            return y;
        }

        static void SetHeight(Transform shutter, float y)
        {
            var p = shutter.localPosition;
            p.y = y;
            shutter.localPosition = p;
        }

        void Refresh()
        {
            string s;
            switch (Phase)
            {
                case EscapePhase.Open: s = "탈출 대기 구역 개방\n구조 요청을 보내십시오"; break;
                case EscapePhase.Closing: s = TimeLeft > 0 ? $"차단문 폐쇄까지\n{Mathf.CeilToInt(TimeLeft)}초" : "차단문 폐쇄 중"; break;
                case EscapePhase.Sealed: s = "차단문 폐쇄 완료\n생존자 확인 중"; break;
                case EscapePhase.Standoff: s = "경고: 마피아가 남아 있음\n우주선 접근 보류"; break;
                case EscapePhase.ShipArriving: s = "생존자 확인 완료\n우주선 접근 중"; break;
                case EscapePhase.Boarding: s = "우주선 도착\n탑승하십시오"; break;
                default: s = $"탈출 대기 구역 잠김\n메인 미션 {cleared.Count}/{requiredMainMissions.Length}"; break;
            }
            foreach (var d in displays) if (d && d.text != s) d.text = s;
        }
    }
}
