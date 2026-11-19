using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class ChapterInterface
    {
        private void DrawCampNotice()
        {
            BeginWindow("营地任务告示板");
            float y = 193f;
            DrawCampNoticeEntry("巡路消息", Session.CampNoticeRoute, y);
            string supply = Session.CampNoticeSupply;
            if (!string.IsNullOrEmpty(supply))
            {
                y += 115f;
                DrawCampNoticeEntry("巡路补给", supply, y);
            }
            string nursery = Session.CampNoticeNursery;
            if (!string.IsNullOrEmpty(nursery))
                DrawCampNoticeEntry("伙伴中心苗圃", nursery, y + 115f);

            if (GUI.Button(new Rect(157, 566, 222, 43), "查看营地便笺", button)) Session.ReadCampNoticeNotes();
            if (GUI.Button(new Rect(391, 566, 222, 43), "查看雾屿航图", button)) Session.SetPanel(GamePanel.WorldMap);
            CloseButton();
        }

        private void DrawCampNoticeEntry(string label, string text, float y)
        {
            var area = new Rect(157, y, 964, 101);
            GUI.Box(area, GUIContent.none, card);
            GUI.Label(new Rect(area.x + 18, y + 8, area.width - 36, 34), label, heading);
            GUI.Label(new Rect(area.x + 18, y + 48, area.width - 36, 46), text, body);
        }
    }
}
