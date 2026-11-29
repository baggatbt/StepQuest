using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepQuest.Adventure
{
    public partial class AdventureScreen
    {
        sealed class MapMarker
        {
            public RegionNode node;
            public Image frame, portrait, badge;
            public TMP_Text caption;
        }

        const string LastRegionKey = "StepQuest.Overworld.Region";
        const float MapHeader = 68, MapFooter = 46, MapDetails = 218;
        readonly List<MapMarker> mapMarkers = new();
        readonly List<(RectTransform rect, Vector2 from, Vector2 to)> mapTrails = new();
        readonly List<(Sprite sprite, Texture2D texture)> mapIcons = new();
        GameObject overworldRoot;
        RegionMapDefinition mapRegion;
        RegionNode selectedNode;
        ScrollRect mapScroll;
        RectTransform mapWindow, mapBody, mapDetails;
        TMP_Text mapBalance, mapProgress, mapNotice;
        RectTransform mapProgressFill;
        Sprite lockedIcon, clearedIcon, farmIcon, readyIcon;
        HashSet<string> newRoutes;
        Button mapEntry;
        int mapEntryCost;
        bool previewMap;
        Vector2 mapViewportSize;

        void ShowAdventureMap() => OpenAdventureMap();

        void OpenAdventureMap(string focus = null, OverworldVisit visit = null)
        {
            var hub = townHub;
            if (hub == null) return;
            var region = hub.regions.Find(candidate => candidate != null && candidate.IsUnlocked(hub) &&
                candidate.id == (visit?.regionId ?? PlayerPrefs.GetString(LastRegionKey)));
            if (focus != null && region?.Find(focus) == null)
                region = hub.regions.Find(candidate => candidate != null && candidate.IsUnlocked(hub) && candidate.Find(focus) != null);
            region ??= hub.regions.Find(candidate => candidate != null && candidate.IsUnlocked(hub));
            if (region == null) return;
            Close();
            HuntProgress.TryDeliverPendingReward();
            mapRegion = region;
            PlayerPrefs.SetString(LastRegionKey, region.id);
            newRoutes = visit?.openBefore == null ? null : region.nodes.Where(node => node != null &&
                node.IsAvailable(hub) && !visit.openBefore.Contains(node.encounterId)).Select(node => node.encounterId).ToHashSet();
            BuildAdventureMap();
            var node = region.Find(focus ?? visit?.nodeId ?? "");
            if (node != null) SelectMapNode(node);
            Canvas.ForceUpdateCanvases();
            mapScroll.verticalNormalizedPosition = visit?.scroll ?? PlayerPrefs.GetFloat(ScrollKey(region), 0);
            if (focus != null && visit == null && node != null) FocusMapNode(node);
            RefreshMap();
        }

        void ShowMapDungeon()
        {
            var active = DungeonProgress.Current?.dungeonId;
            var dungeon = townHub.dungeons.FirstOrDefault(entry => DungeonProgress.IsUnlocked(entry) &&
                !DungeonProgress.IsCompleted(entry.id));
            OpenAdventureMap(active ?? dungeon?.id ?? townHub.dungeons.FirstOrDefault()?.id);
        }

        void BuildAdventureMap(bool preview = false)
        {
            previewMap = preview;
            ui.Scale = UiScale;
            var screen = Image("Overworld adventure", transform, null);
            screen.color = ui.Theme.ink;
            screen.transform.SetAsLastSibling();
            overworldRoot = screen.gameObject;
            var headerBackdrop = preview ? null : ui.HeaderBackdrop(screen.transform);
            mapWindow = Rect("Map safe area", screen.transform);
            var minimum = new Vector2(.025f, .035f);
            var maximum = new Vector2(.975f, 1);
            if (preview) Place(mapWindow, minimum, maximum);
            else mapWindow.gameObject.AddComponent<RpgSafeWindow>().SetBounds(minimum, maximum, headerBackdrop);

            var viewport = Rect("Region viewport", mapWindow);
            viewport.gameObject.AddComponent<RectMask2D>();
            var dragArea = viewport.gameObject.AddComponent<Image>();
            dragArea.color = ui.Theme.inset;
            mapScroll = viewport.gameObject.AddComponent<ScrollRect>();
            mapScroll.viewport = viewport;
            mapScroll.horizontal = false;
            mapScroll.movementType = ScrollRect.MovementType.Clamped;
            UpdateMapViewport(false);

            Canvas.ForceUpdateCanvases();
            float width = viewport.rect.width > 0 ? viewport.rect.width : 450 * UiScale;
            float height = Mathf.Max(width * 1.30f, viewport.rect.height);
            mapBody = Rect("Region art and encounters", viewport);
            mapBody.anchorMin = new Vector2(0, 1);
            mapBody.anchorMax = Vector2.one;
            mapBody.pivot = new Vector2(.5f, 1);
            mapBody.sizeDelta = new Vector2(0, height);
            mapBody.anchoredPosition = Vector2.zero;
            mapScroll.content = mapBody;
            mapViewportSize = viewport.rect.size;
            var art = Image("Landscape", mapBody, mapRegion.background);
            art.raycastTarget = false;
            art.color = mapRegion.background != null ? Color.white : ui.Theme.window;
            foreach (var path in mapRegion.paths) DrawMapPath(path, new Vector2(width, height));

            lockedIcon = MapIcon("01110", "01010", "11111", "11011", "11111");
            clearedIcon = MapIcon("00001", "00011", "10110", "11100", "01000");
            farmIcon = MapIcon("01110", "10101", "10111", "10001", "01110");
            readyIcon = MapIcon("11111", "10101", "11111", "11111", "11111");
            foreach (var node in mapRegion.nodes)
                if (node != null) BuildMarker(node);

            var header = ui.Panel(mapWindow, "Region heading");
            ui.ApplyFrame(header, ui.Surface);
            PinTop(header.rectTransform, MapHeader);
            var back = ui.Button(header.transform, "Back", OpenTown, RpgButtonKind.Navigation);
            Place(back.GetComponent<RectTransform>(), new Vector2(.02f, .15f), new Vector2(.18f, .86f));
            var title = MapText(header.transform, mapRegion.title, ui.Theme.headingSize, new Vector2(.21f, .48f), new Vector2(.71f, .94f), true);
            title.alignment = TextAlignmentOptions.MidlineLeft;
            mapNotice = MapText(header.transform, "", ui.Theme.secondarySize, new Vector2(.21f, .10f), new Vector2(.96f, .48f));
            mapNotice.alignment = TextAlignmentOptions.MidlineLeft;
            mapNotice.color = ui.Theme.gold;
            mapBalance = ui.IconValue(header.transform, "Step bank", ui.Steps, "", 22);
            Place((RectTransform)mapBalance.transform.parent, new Vector2(.72f, .46f), new Vector2(.973f, .94f));

            var footer = ui.Panel(mapWindow, "Regional completion");
            ui.ApplyFrame(footer, ui.Surface);
            PinBottom(footer.rectTransform, 0, MapFooter);
            mapProgress = MapText(footer.transform, "", ui.Theme.secondarySize, new Vector2(.04f, .38f), new Vector2(.63f, .96f));
            mapProgress.alignment = TextAlignmentOptions.MidlineLeft;
            var track = Image("Completion meter", footer.transform, null);
            track.raycastTarget = false;
            track.color = ui.Theme.inset;
            Place(track.rectTransform, new Vector2(.04f, .20f), new Vector2(.63f, .33f));
            var fill = Image("Cleared portion", track.transform, null);
            fill.raycastTarget = false;
            fill.color = ui.Theme.gold;
            mapProgressFill = fill.rectTransform;
            bool hasRegions = townHub.regions.Count > 1;
            bool hasGearGoal = Smith?.TrackedGoal != null;
            if (hasGearGoal)
            {
                var tracking = ui.Button(footer.transform, "Gear goal", () =>
                {
                    var visit = CaptureMapVisit();
                    ShowGearGoal(() => OpenAdventureMap(visit: visit));
                }, RpgButtonKind.Navigation);
                mapProgress.textWrappingMode = TextWrappingModes.NoWrap;
                Place(tracking.GetComponent<RectTransform>(),
                    new Vector2(hasRegions ? .48f : .69f, .06f), new Vector2(hasRegions ? .73f : .98f, .94f));
            }
            if (hasRegions)
            {
                var regions = ui.Button(footer.transform, "Regions", ShowRegions, RpgButtonKind.Navigation);
                Place(regions.GetComponent<RectTransform>(), new Vector2(.74f, .06f), new Vector2(.98f, .94f));
                if (hasGearGoal)
                {
                    mapProgress.rectTransform.anchorMax = new Vector2(.45f, .96f);
                    track.rectTransform.anchorMax = new Vector2(.45f, .33f);
                }
            }

            var details = ui.Panel(mapWindow, "Encounter details");
            ui.ApplyFrame(details, ui.Surface);
            mapDetails = details.rectTransform;
            PinBottom(mapDetails, MapFooter, MapDetails);
            details.gameObject.SetActive(false);
        }

        void DrawMapPath(RegionPath path, Vector2 size)
        {
            if (path == null) return;
            var from = mapRegion.Find(path.from);
            var to = mapRegion.Find(path.to);
            if (from == null || to == null) return;
            var points = new List<Vector2> { from.position };
            points.AddRange(path.bends);
            points.Add(to.position);
            for (int i = 1; i < points.Count; i++)
            {
                var segment = Image("Trail " + path.from + " to " + path.to, mapBody, null);
                segment.raycastTarget = false;
                segment.color = new Color32(118, 91, 48, 171);
                var rect = segment.rectTransform;
                rect.anchorMin = rect.anchorMax = Vector2.zero;
                mapTrails.Add((rect, points[i - 1], points[i]));
                LayoutTrail(rect, points[i - 1], points[i], size);
                var center = Image("Trail surface", rect, null);
                center.color = new Color32(201, 164, 88, 202);
                center.raycastTarget = false;
                Place(center.rectTransform, new Vector2(0, .3f), new Vector2(1, .7f));
            }
        }

        void LateUpdate()
        {
            if (mapScroll != null && (mapScroll.viewport.rect.size - mapViewportSize).sqrMagnitude > 1)
                FitMapBody();
        }

        void FitMapBody()
        {
            if (mapScroll == null || mapBody == null) return;
            mapViewportSize = mapScroll.viewport.rect.size;
            var size = new Vector2(mapViewportSize.x, Mathf.Max(mapViewportSize.y, mapViewportSize.x * 1.30f));
            float progress = Mathf.Clamp01(mapScroll.verticalNormalizedPosition);
            mapBody.sizeDelta = new Vector2(0, size.y);
            foreach (var (rect, from, to) in mapTrails) LayoutTrail(rect, from, to, size);
            mapScroll.StopMovement();
            mapScroll.verticalNormalizedPosition = progress;
            if (selectedNode != null) KeepMapNodeVisible(selectedNode);
        }

        void LayoutTrail(RectTransform rect, Vector2 from, Vector2 to, Vector2 size)
        {
            Vector2 a = Vector2.Scale(from, size), b = Vector2.Scale(to, size);
            rect.anchoredPosition = (a + b) * .5f;
            rect.sizeDelta = new Vector2(Vector2.Distance(a, b) + 4 * UiScale, 7 * UiScale);
            rect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        }

        void BuildMarker(RegionNode node)
        {
            var surface = Image(node.Title(townHub), mapBody, null);
            surface.color = Color.clear;
            var target = surface.rectTransform;
            target.anchorMin = target.anchorMax = node.position;
            target.sizeDelta = new Vector2(76, 73) * UiScale;
            target.anchoredPosition = Vector2.zero;
            var button = surface.gameObject.AddComponent<Button>();
            button.targetGraphic = surface;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => SelectMapNode(node));

            var frame = ui.Panel(target, "Encounter marker");
            frame.raycastTarget = false;
            Place(frame.rectTransform, new Vector2(.14f, .23f), new Vector2(.86f, .99f));
            var portrait = Image("Location icon", frame.transform,
                node.type == RegionNodeType.Dungeon ? node.landmark ?? mapRegion.dungeonMarker : node.Hunt(townHub)?.Portrait);
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            Place(portrait.rectTransform, new Vector2(.14f, .12f), new Vector2(.86f, .88f));

            var banner = ui.Nameplate(target, "Encounter name");
            banner.raycastTarget = false;
            Place(banner.rectTransform, new Vector2(-.28f, -.06f), new Vector2(1.28f, .29f));
            var caption = MapText(banner.transform, node.Title(townHub), ui.Theme.secondarySize, new Vector2(.025f, .03f), new Vector2(.975f, .97f));
            var badgeBG = ui.Panel(target, "State marker", true);
            badgeBG.raycastTarget = false;
            Place(badgeBG.rectTransform, new Vector2(.69f, .69f), new Vector2(.99f, 1.01f));
            var badge = Image("Node state", badgeBG.transform, null);
            badge.raycastTarget = false;
            badge.preserveAspect = true;
            Place(badge.rectTransform, new Vector2(.24f, .24f), new Vector2(.76f, .76f));
            mapMarkers.Add(new MapMarker { node = node, frame = frame, portrait = portrait, caption = caption, badge = badge });
        }

        void RefreshMap()
        {
            if (overworldRoot == null) return;
            int bank = PlayerData.Instance?.inGameSteps ?? 0;
            mapBalance.text = bank.ToString("N0");
            var recommendation = mapRegion.nodes.FirstOrDefault(node => node != null && !node.IsCleared && node.IsAvailable(townHub));
            var remaining = recommendation ?? mapRegion.nodes.FirstOrDefault(node => node != null && !node.IsCleared);
            var revealed = newRoutes == null ? null : mapRegion.nodes.FirstOrDefault(node => node != null && newRoutes.Contains(node.encounterId));
            mapNotice.text = revealed != null ? "New · " + revealed.Title(townHub) +
                (newRoutes.Count > 1 ? " +" + (newRoutes.Count - 1) : "") :
                remaining != null ? (recommendation != null ? "Next · " : "Locked · ") + remaining.Title(townHub) : "Region conquered";
            int count = mapMarkers.Count(marker => marker.node.countsForCompletion);
            int cleared = mapMarkers.Count(marker => marker.node.countsForCompletion && marker.node.IsCleared);
            mapProgress.text = cleared + " / " + count + " cleared";
            if (Smith?.TrackedGoal is { } gearGoal) mapProgress.text += " · " + gearGoal.ShortProgress;
            mapProgressFill.anchorMax = new Vector2(count == 0 ? 0 : (float)cleared / count, 1);
            var assignments = FarmingProgress.Assignments.ToArray();
            foreach (var marker in mapMarkers)
            {
                var node = marker.node;
                bool available = node.IsAvailable(townHub);
                bool farming = assignments.Any(entry => entry.huntId == node.encounterId);
                bool farmReady = assignments.Any(entry => entry.huntId == node.encounterId && FarmingProgress.Progress(entry) == entry.target);
                marker.portrait.color = available ? Color.white : new Color32(141, 141, 136, 255);
                marker.caption.color = available ? ui.Theme.light : ui.Theme.muted;
                marker.badge.sprite = !available ? lockedIcon : farming ? (farmReady ? readyIcon : farmIcon) :
                    node.IsCleared ? clearedIcon : null;
                marker.badge.transform.parent.gameObject.SetActive(marker.badge.sprite != null);
                marker.badge.color = farmReady ? ui.Theme.gold : node.IsCleared && !farming ? new Color32(174, 222, 125, 255) : ui.Theme.light;
                bool highlight = node == selectedNode || node == recommendation || newRoutes?.Contains(node.encounterId) == true;
                marker.frame.color = highlight ? new Color32(255, 217, 132, 255) : !available ? new Color32(156, 149, 130, 255) :
                    node.type == RegionNodeType.Elite ? new Color32(236, 174, 134, 255) : Color.white;
            }
            if (mapEntry != null)
                mapEntry.interactable = bank >= mapEntryCost && !HuntProgress.HasPendingReward;
        }

        void FocusMapNode(RegionNode node)
        {
            float visible = mapScroll.viewport.rect.height;
            float contentHeight = mapBody.rect.height;
            if (contentHeight > visible)
                mapScroll.verticalNormalizedPosition = Mathf.Clamp01((node.position.y * contentHeight - visible * .5f) / (contentHeight - visible));
        }

        void SelectMapNode(RegionNode node)
        {
            selectedNode = node;
            mapDetails.gameObject.SetActive(true);
            UpdateMapViewport(true);
            RenderMapDetails();
            KeepMapNodeVisible(node);
            RefreshMap();
        }

        void KeepMapNodeVisible(RegionNode node)
        {
            Canvas.ForceUpdateCanvases();
            float visible = mapScroll.viewport.rect.height;
            float height = mapBody.rect.height;
            float overflow = height - visible;
            if (overflow <= 0) return;
            float bottom = Mathf.Clamp01(mapScroll.verticalNormalizedPosition) * overflow;
            float center = node.position.y * height;
            float clearance = 42 * UiScale;
            if (center - clearance < bottom) mapScroll.verticalNormalizedPosition = Mathf.Clamp01((center - clearance) / overflow);
            else if (center + clearance > bottom + visible)
                mapScroll.verticalNormalizedPosition = Mathf.Clamp01((center + clearance - visible) / overflow);
        }

        void HideMapDetails()
        {
            selectedNode = null;
            mapEntry = null;
            ClearMapDetailRows();
            mapDetails.gameObject.SetActive(false);
            UpdateMapViewport(false);
            RefreshMap();
        }

        void UpdateMapViewport(bool expanded)
        {
            var viewport = mapScroll.viewport;
            viewport.offsetMin = new Vector2(0, (MapFooter + (expanded ? MapDetails : 0)) * UiScale);
            viewport.offsetMax = new Vector2(0, -MapHeader * UiScale);
        }

        void ShowRegions()
        {
            OpenPanel();
            Label("Regions", 32);
            foreach (var region in townHub.regions.Where(region => region != null))
            {
                var entry = MakeButton(content, region.title, () =>
                {
                    PlayerPrefs.SetString(LastRegionKey, region.id);
                    OpenAdventureMap();
                });
                entry.interactable = region.IsUnlocked(townHub);
                if (!entry.interactable)
                {
                    var previous = townHub.regions.Find(candidate => candidate?.id == region.requiredRegionId);
                    if (previous != null && !previous.Complete) Label("Complete " + previous.title, 20);
                    var requirements = RegionProgress.Requirements(townHub, 0, null, region.requiredDungeonId);
                    if (requirements.Length > 0) Label(requirements, 20);
                }
            }
            MakeButton(content, "Back to map", ShowAdventureMap);
        }

        void LaunchFromMap(System.Func<bool> launch)
        {
            var visit = CaptureMapVisit();
            if (launch())
            {
                OverworldVisit.Remember(visit);
                SaveMapPosition();
            }
            else RefreshMap();
        }

        OverworldVisit CaptureMapVisit() => new OverworldVisit
            {
                regionId = mapRegion.id, nodeId = selectedNode?.encounterId,
                scroll = mapScroll.verticalNormalizedPosition,
                openBefore = mapRegion.nodes.Where(node => node != null && node.IsAvailable(townHub)).Select(node => node.encounterId).ToHashSet()
            };

        static string ScrollKey(RegionMapDefinition region) => "StepQuest.Overworld.Scroll." + region.id;

        void SaveMapPosition()
        {
            if (previewMap || mapRegion == null || mapScroll == null) return;
            PlayerPrefs.SetFloat(ScrollKey(mapRegion), Mathf.Clamp01(mapScroll.verticalNormalizedPosition));
            PlayerPrefs.Save();
        }

        void CloseOverworld()
        {
            if (overworldRoot == null) return;
            SaveMapPosition();
            overworldRoot.SetActive(false);
            Destroy(overworldRoot);
            overworldRoot = null;
            mapRegion = null;
            mapScroll = null;
            mapEntry = null;
            selectedNode = null;
            mapMarkers.Clear();
            mapTrails.Clear();
            ReleaseMapIcons();
        }

        void ReleaseMapIcons()
        {
            foreach (var (sprite, texture) in mapIcons)
            {
                if (Application.isPlaying) { Destroy(sprite); Destroy(texture); }
                else { DestroyImmediate(sprite); DestroyImmediate(texture); }
            }
            mapIcons.Clear();
        }

        Sprite MapIcon(params string[] rows)
        {
            int size = rows.Length;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    if (rows[y][x] == '1') pixels[(size - 1 - y) * size + x] = new Color32(255, 255, 255, 255);
            texture.SetPixels32(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f);
            mapIcons.Add((sprite, texture));
            return sprite;
        }

        TMP_Text MapText(Transform parent, string text, float size, Vector2 min, Vector2 max, bool heading = false)
        {
            var label = heading ? ui.Text(parent, text, size) : ui.Body(parent, text, size);
            Place(label.rectTransform, min, max);
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMax = size * UiScale;
            label.fontSizeMin = Mathf.Max(12, size - 5) * UiScale;
            label.overflowMode = TextOverflowModes.Truncate;
            return label;
        }

        void PinTop(RectTransform rect, float height)
        {
            Place(rect, new Vector2(0, 1), Vector2.one);
            rect.offsetMin = new Vector2(0, -height * UiScale);
        }

        void PinBottom(RectTransform rect, float bottom, float height)
        {
            Place(rect, Vector2.zero, new Vector2(1, 0));
            rect.offsetMin = new Vector2(0, bottom * UiScale);
            rect.offsetMax = new Vector2(0, (bottom + height) * UiScale);
        }
    }
}
