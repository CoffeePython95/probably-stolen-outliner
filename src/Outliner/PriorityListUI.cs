using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Outliner;

internal sealed class PriorityRow
{
    internal RectTransform Rect;
    internal Image Background;
    internal TextMeshProUGUI Label;
    internal OutlineKind Kind;
}

/// <summary>
/// Small vertical drag list used by the Mods screen to choose warning outline
/// priority. Rows swap as the pointer moves over them; the order is written to
/// the config entry immediately and mirrored into a hidden input for apply.
/// </summary>
public sealed class PriorityDragList : MonoBehaviour
{
    private static readonly Color NormalBackground = new Color(0.09f, 0.1f, 0.13f, 0.65f);
    private static readonly Color ActiveBackground = new Color(0.24f, 0.24f, 0.29f, 0.9f);

    private RectTransform listRoot;
    private List<PriorityRow> rows;
    private ConfigEntry<string> entry;
    private CustomUIElement hiddenInput;
    private int draggedIndex = -1;

    internal void Initialize(
        RectTransform listRoot,
        List<PriorityRow> rows,
        ConfigEntry<string> entry,
        CustomUIElement hiddenInput)
    {
        this.listRoot = listRoot;
        this.rows = rows;
        this.entry = entry;
        this.hiddenInput = hiddenInput;

        for (int i = 0; i < rows.Count; i++)
        {
            PriorityDragRow drag = rows[i].Rect.gameObject.GetComponent<PriorityDragRow>();
            if (drag == null)
            {
                drag = rows[i].Rect.gameObject.AddComponent<PriorityDragRow>();
            }

            drag.List = this;
            drag.Index = i;
            rows[i].Background.color = NormalBackground;
        }

        RefreshColors();
        Save();
    }

    internal void RefreshColors()
    {
        if (rows == null)
        {
            return;
        }

        for (int i = 0; i < rows.Count; i++)
        {
            PriorityRow row = rows[i];
            if (row.Label != null)
            {
                row.Label.color = OutlineKinds.PriorityColor(row.Kind);
            }
        }
    }

    internal void BeginDrag(PriorityDragRow row)
    {
        if (rows == null || row == null)
        {
            return;
        }

        draggedIndex = row.Index;
        if (draggedIndex >= 0 && draggedIndex < rows.Count)
        {
            rows[draggedIndex].Background.color = ActiveBackground;
        }
    }

    internal void Drag(PointerEventData eventData)
    {
        if (rows == null || draggedIndex < 0)
        {
            return;
        }

        Camera camera = eventData.pressEventCamera;
        float pointerY = eventData.position.y;
        int target = draggedIndex;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < rows.Count; i++)
        {
            Vector2 center = RectTransformUtility.WorldToScreenPoint(camera, rows[i].Rect.position);
            float distance = Mathf.Abs(pointerY - center.y);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                target = i;
            }
        }

        if (target != draggedIndex)
        {
            PriorityRow moving = rows[draggedIndex];
            rows.RemoveAt(draggedIndex);
            target = Mathf.Clamp(target, 0, rows.Count);
            rows.Insert(target, moving);
            draggedIndex = target;
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].Rect.SetSiblingIndex(i);
                PriorityDragRow drag = rows[i].Rect.GetComponent<PriorityDragRow>();
                if (drag != null)
                {
                    drag.Index = i;
                }
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(listRoot);
        }
    }

    internal void EndDrag(PriorityDragRow row)
    {
        if (rows != null)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].Background.color = NormalBackground;
            }
        }

        draggedIndex = -1;
        Save();
    }

    internal void ResetOrder(OutlineKind[] order)
    {
        if (rows == null || order == null)
        {
            return;
        }

        List<PriorityRow> next = new List<PriorityRow>(rows.Count);
        for (int i = 0; i < order.Length; i++)
        {
            for (int j = 0; j < rows.Count; j++)
            {
                if (rows[j].Kind == order[i] && !next.Contains(rows[j]))
                {
                    next.Add(rows[j]);
                    break;
                }
            }
        }

        for (int i = 0; i < rows.Count; i++)
        {
            if (!next.Contains(rows[i]))
            {
                next.Add(rows[i]);
            }
        }

        rows.Clear();
        rows.AddRange(next);
        for (int i = 0; i < rows.Count; i++)
        {
            rows[i].Rect.SetSiblingIndex(i);
            PriorityDragRow drag = rows[i].Rect.GetComponent<PriorityDragRow>();
            if (drag != null)
            {
                drag.Index = i;
            }
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(listRoot);
        RefreshColors();
        Save();
    }

    private void Save()
    {
        if (rows == null)
        {
            return;
        }

        List<string> names = new List<string>(rows.Count);
        for (int i = 0; i < rows.Count; i++)
        {
            names.Add(OutlineKinds.Key(rows[i].Kind));
        }

        string order = string.Join(",", names);
        hiddenInput?.SetString(order);
        entry?.Set(order);
        ModSettings.Save();
        OutlineController.RefreshAll();
    }
}

public sealed class PriorityDragRow : MonoBehaviour,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{
    internal PriorityDragList List;
    internal int Index;

    public void OnBeginDrag(PointerEventData eventData)
    {
        List?.BeginDrag(this);
    }

    public void OnDrag(PointerEventData eventData)
    {
        List?.Drag(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        List?.EndDrag(this);
    }
}
