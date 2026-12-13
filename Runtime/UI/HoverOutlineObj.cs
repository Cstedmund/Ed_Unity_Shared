// Last edited: 2026-10-27
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;

namespace Porkychopie {
    public class HoverOutlineObj : MonoBehaviour {
        [SerializeField] Outline[] outlinesTrg;
        [SerializeField] EventTrigger eventTrigger;
        [SerializeField] bool hideOnStart = true;

        void Initial() {
            outlinesTrg = GetComponentsInChildren<Outline>(true);
        }

        void RegisterTrigger(EventTriggerType eventID, UnityAction<BaseEventData> action) {
            eventTrigger.EventTriggerContainType(eventID, out bool isContain, out EventTrigger.Entry entry);

            if (!isContain) {
                entry = new EventTrigger.Entry();
                entry.eventID = eventID;
                eventTrigger.triggers.Add(entry);
            }

            if (entry.callback == null) entry.callback = new EventTrigger.TriggerEvent();
            entry.callback.RemoveAllListeners();
            entry.callback.AddListener(action);
        }

        void Start() {
            Initial();
            // AddComponent<EventTrigger> is illegal inside OnValidate, so the component is
            // fetched/created here at runtime instead and only refreshed in the Inspector.
            eventTrigger = gameObject.GetOrAdd<EventTrigger>();

            if (hideOnStart) ToggleOutline(false);

            RegisterTrigger(EventTriggerType.PointerEnter, data => { this.ToggleOutline(true); });
            RegisterTrigger(EventTriggerType.PointerExit, data => { this.ToggleOutline(false); });
        }

        void OnValidate() {
            Initial();
        }

        void OnDisable() {
            ToggleOutline(false);
        }

        public void ToggleOutline() {
            ToggleOutline(!IsOutlineOn());
        }

        public void ToggleOutline(bool opt) {
            if (outlinesTrg == null) return;
            foreach (var obj in outlinesTrg) {
                if (obj != null) obj.enabled = opt;
            }
        }

        public bool IsOutlineOn() {
            if (outlinesTrg == null) return false;
            foreach (var obj in outlinesTrg) {
                if (obj != null && obj.enabled) return true;
            }
            return false;
        }
    }
}
