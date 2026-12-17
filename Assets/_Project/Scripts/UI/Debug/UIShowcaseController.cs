using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Project_D.Core;

namespace Project_D.UI
{
    /// <summary>
    /// Controller runtime cho scene UIShowcase.unity giúp bật/tắt nhanh từng Panel để kiểm tra giao diện.
    /// </summary>
    public class UIShowcaseController : MonoBehaviour
    {
        [Serializable]
        public struct PanelEntry
        {
            public string Label;
            public GameObject Target;
        }

        [SerializeField] private List<PanelEntry> _panels = new List<PanelEntry>();

        public void SetEntries(List<PanelEntry> entries)
        {
            _panels = entries ?? new List<PanelEntry>();
        }

        public void ShowOnly(int index)
        {
            for (int i = 0; i < _panels.Count; i++)
            {
                GameObject go = _panels[i].Target;
                if (go == null) continue;

                bool show = (i == index);
                if (go.GetComponent<Canvas>() != null)
                {
                    SubCanvasPanelUtility.SetVisible(go, show, UILayerOrder.QUEUED_MODAL);
                }
                else
                {
                    go.SetActive(show);
                }
            }
        }

        public void HideAll()
        {
            ShowOnly(-1);
        }
    }
}
