using System;
using System.Collections.Generic;
using OpenCampus.Embodiment;
using UnityEngine;
using UnityEngine.InputSystem;
using static Paper;

public partial class Letter
{
#if UNITY_EDITOR
    public static GameObject PrintStudent(bool source = false)
    {
        var parent = new GameObject("Student");
        var model = new ExploreWalker(parent.transform, null, null, outfit: new PlayerProfile { model = Figure.Doll, avatarId = "student.ajian", equipped = Gear.Scarf }, sourceGeometry: source);
        model.StoryFrame(Vector3.zero, 0, 0, Vector3.zero, 1);
        return parent;
    }
#endif
    const int ExtraCardsPerPage = 12;
    bool firstBinding, focusId, oldChapter, earlierProgress;
    Figure selectedFigure;
    string selectedExtraAvatarId;
    int readerPage;
    string readerId, formError;
    GUIStyle readerField;
    Edition Copy => Edition.Text;

    static bool IsPrimaryReaderActor(string actorId) =>
        string.Equals(actorId, "cat.orange", StringComparison.Ordinal) ||
        string.Equals(actorId, "cat.teal", StringComparison.Ordinal) ||
        string.Equals(actorId, "cat.snow", StringComparison.Ordinal) ||
        string.Equals(actorId, "cat.inkwell", StringComparison.Ordinal) ||
        string.Equals(actorId, "student.ajian", StringComparison.Ordinal) ||
        string.Equals(actorId, "student.ajian3d", StringComparison.Ordinal) ||
        string.Equals(actorId, "naiwa.classic", StringComparison.Ordinal);

    static List<ActorDefinition> CollectExtraActors()
    {
        var actors = EmbodimentBridge.Catalog.Actors;
        var extras = new List<ActorDefinition>(actors.Count);
        for (int i = 0; i < actors.Count; i++)
        {
            if (!IsPrimaryReaderActor(actors[i].id))
            {
                extras.Add(actors[i]);
            }
        }
        return extras;
    }

    void WelcomeInput(Keyboard keys)
    {
        if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame ||
            keys.spaceKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame) Unseal();
    }

    void Unseal()
    {
        firstBinding = !PlayerProfile.Valid(PlayerProfile.Current.id);
        OpenFlyleaf();
    }

    void WelcomePage()
    {
        Dim(.60f);
        Picture("Flyleaf", 238, 87, 804, 535);
        Picture("TapeStrip", 531, 87, 218, 43);
        Picture("Marks/Pen", 603, 154, 74, 74);
        BookType(Copy.title, new Rect(277, 236, 726, 83), 58, Blue);
        Face(Copy.invitation, new Rect(390, 328, 500, 42), 24, Ink, TextAnchor.MiddleCenter);
        Stroke(new Vector2(469, 395), new Vector2(811, 395), 2, BrassInk);
        Face(Copy.dedication, new Rect(317, 411, 646, 50), 20, Petrol, TextAnchor.MiddleCenter);
        if (Flag(new Rect(506, 496, 268, 56), Copy.welcome, true, 21, Berry)) Unseal();
    }

    void OpenIdentity()
    {
        EmbodimentBridge.RefreshDiyCatalog();
        var card = PlayerProfile.Current;
        readerId = PlayerProfile.Valid(card.id) ? card.id : MenuText.Text.guest;
        oldChapter = LegacyRecords.Retired;
        selectedFigure = card.model;
        selectedExtraAvatarId = null;
        readerPage = 0;

        string activeId = card.ResolvedAvatarId;
        if (!string.IsNullOrEmpty(activeId) && !IsPrimaryReaderActor(activeId))
        {
            var extras = CollectExtraActors();
            for (int i = 0; i < extras.Count; i++)
            {
                if (string.Equals(extras[i].id, activeId, StringComparison.Ordinal))
                {
                    selectedExtraAvatarId = extras[i].id;
                    readerPage = 1 + i / ExtraCardsPerPage;
                    break;
                }
            }
        }

        formError = null;
        coverPage = CoverPage.Identity;
        focusId = true;
    }

    void IdentityInput(Keyboard keys)
    {
        if (!firstBinding && keys.escapeKey.wasPressedThisFrame) { BackToCover(); return; }
        if (keys.tabKey.wasPressedThisFrame)
        {
            if (readerPage == 0)
            {
                int slot = Array.IndexOf(PaperCast.Readers, selectedFigure);
                if (slot < 0) slot = 0;
                int count = PaperCast.Readers.Length;
                selectedFigure = PaperCast.Readers[(slot + (keys.shiftKey.isPressed ? count - 1 : 1)) % count];
                selectedExtraAvatarId = null;
            }
            else
            {
                var extras = CollectExtraActors();
                if (extras.Count > 0)
                {
                    int slot = 0;
                    for (int i = 0; i < extras.Count; i++)
                    {
                        if (string.Equals(extras[i].id, selectedExtraAvatarId, StringComparison.Ordinal))
                        {
                            slot = i;
                            break;
                        }
                    }
                    int next = (slot + (keys.shiftKey.isPressed ? extras.Count - 1 : 1)) % extras.Count;
                    selectedExtraAvatarId = extras[next].id;
                    readerPage = 1 + next / ExtraCardsPerPage;
                }
                else
                {
                    readerPage = 0;
                    selectedExtraAvatarId = null;
                }
            }
            PaperAction(turnLeaf);
            focusId = true;
        }
        if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame) ConfirmReader();
    }

    void ConfirmReader()
    {
        if (!PlayerProfile.Valid(readerId))
        {
            formError = string.IsNullOrWhiteSpace(readerId) ? Copy.missing : Copy.invalid;
            focusId = true;
            return;
        }
        var card = PlayerProfile.Current;
        bool saved = !string.IsNullOrEmpty(selectedExtraAvatarId)
            ? card.SaveAvatar(readerId, selectedExtraAvatarId)
            : card.Save(readerId, selectedFigure, card.equipped);
        if (!saved) { formError = Copy.writeError; return; }
        earlierProgress = LocalRecords.EarlierProgress;
        firstBinding = false;
        PaperAction(turnLeaf);
        menuFocus = 0;
        BackToCover();
    }

    void IdentityPage()
    {
        Dim(.53f);
        Picture("Flyleaf", 152, 7, 976, 706);
        Picture("Marks/Bookmark", 248, 78, 47, 47);
        BookType(Copy.identity, new Rect(309, 70, 412, 58), 34, Blue, TextAnchor.MiddleLeft);
        Face(Copy.model, new Rect(737, 82, 282, 40), 20, Petrol, TextAnchor.MiddleRight);

        var extras = CollectExtraActors();
        int extraPages = extras.Count > 0 ? (extras.Count + ExtraCardsPerPage - 1) / ExtraCardsPerPage : 0;
        int totalPages = 1 + extraPages;
        readerPage = Mathf.Clamp(readerPage, 0, totalPages - 1);

        if (totalPages > 1)
        {
            if (Flag(new Rect(198, 234, 38, 46), "<", false, 18, Blue))
            {
                readerPage = (readerPage + totalPages - 1) % totalPages;
                PaperAction(turnLeaf);
            }
            if (Flag(new Rect(1044, 234, 38, 46), ">", false, 18, Blue))
            {
                readerPage = (readerPage + 1) % totalPages;
                PaperAction(turnLeaf);
            }
        }

        if (readerPage == 0)
        {
            int firstRow = PaperCast.Readers.Length / 2;
            for (int i = 0; i < PaperCast.Readers.Length; i++)
            {
                var reader = PaperCast.Readers[i];
                int column = i < firstRow ? i : i - firstRow;
                int count = i < firstRow ? firstRow : PaperCast.Readers.Length - firstRow;
                // Keep the row between the page arrows when it holds seven cards.
                float pitch = count > 6 ? 112 : 132;
                float x = 640 + (column - count * .5f) * pitch + 4;
                float y = i < firstRow ? 132 : 261;
                bool selected = string.IsNullOrEmpty(selectedExtraAvatarId) && selectedFigure == reader;
                var row = new Rect(x, y, pitch - 8, 121);
                bool hover = row.Contains(Event.current.mousePosition);
                Plate(row, Print("CardStock"), selected ? Cream : Ghost);
                Picture(PaperCast.Portrait(reader), row.center.x - 44, y, 88, 88);
                Face(Copy.models[(int)reader], new Rect(x, y + 85, row.width, 31), 20, selected ? Berry : Blue, TextAnchor.MiddleCenter);
                Fill(x, y + 116, row.width, selected ? 5 : 2, selected ? Red : hover ? Blue : BrassInk);
                if (Hit(row))
                {
                    selectedFigure = reader;
                    selectedExtraAvatarId = null;
                    focusId = true;
                    PaperAction(turnLeaf);
                }
            }
        }
        else
        {
            int startIndex = (readerPage - 1) * ExtraCardsPerPage;
            int visibleCount = Mathf.Min(ExtraCardsPerPage, extras.Count - startIndex);
            int firstRow = visibleCount <= 6 ? visibleCount : (visibleCount + 1) / 2;
            for (int j = 0; j < visibleCount; j++)
            {
                var actor = extras[startIndex + j];
                int column = j < firstRow ? j : j - firstRow;
                int count = j < firstRow ? firstRow : visibleCount - firstRow;
                float x = 640 + (column - count * .5f) * 132 + 4;
                float y = j < firstRow ? 132 : 261;
                bool selected = string.Equals(selectedExtraAvatarId, actor.id, StringComparison.Ordinal);
                var row = new Rect(x, y, 124, 121);
                bool hover = row.Contains(Event.current.mousePosition);
                Plate(row, Print("CardStock"), selected ? Cream : Ghost);
                if (!string.IsNullOrWhiteSpace(actor.portraitResource) &&
                    Resources.Load<Texture2D>("Stationery/" + actor.portraitResource) != null)
                {
                    Picture(actor.portraitResource, x + 18, y, 88, 88);
                }
                else
                {
                    Fill(x + 30, y + 12, 64, 64, actor.accentHex);
                    Face("3D", new Rect(x + 30, y + 20, 64, 48), 22, Cream, TextAnchor.MiddleCenter);
                }
                Face(actor.displayName, new Rect(x, y + 85, 124, 31), 18, selected ? Berry : Blue, TextAnchor.MiddleCenter);
                Fill(x, y + 116, 124, selected ? 5 : 2, selected ? Red : hover ? Blue : BrassInk);
                if (Hit(row))
                {
                    selectedExtraAvatarId = actor.id;
                    focusId = true;
                    PaperAction(turnLeaf);
                }
            }
        }

        string caption = Copy.modelLines[(int)selectedFigure];
        if (!string.IsNullOrEmpty(selectedExtraAvatarId) &&
            EmbodimentBridge.Catalog.TryGetActor(selectedExtraAvatarId, out ActorDefinition extraActor))
        {
            caption = string.IsNullOrWhiteSpace(extraActor.subtitle)
                ? extraActor.displayName
                : extraActor.displayName + "   /   " + extraActor.subtitle;
        }
        Face(caption, new Rect(250, 388, 780, 38), 19, Petrol, TextAnchor.MiddleCenter);
        Face(Copy.name, new Rect(263, 434, 130, 50), 24, Blue);
        readerField ??= new GUIStyle(GUI.skin.textField)
        {
            font = font,
            fontSize = 26,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(16, 16, 3, 3),
            richText = false
        };
        readerField.normal.background = readerField.hover.background = readerField.focused.background = Texture2D.whiteTexture;
        readerField.normal.textColor = readerField.hover.textColor = readerField.focused.textColor = Dye(Ink);
        GUI.backgroundColor = Dye(Ghost);
        GUI.SetNextControlName("ReaderID");
        string typed = TouchEntry.Field("ReaderID", new Rect(393, 434, 612, 50), readerId, Copy.idLimit + 1, readerField);
        GUI.backgroundColor = Color.white;
        if (typed != readerId) { readerId = typed; formError = null; }
        if (focusId && !TouchScreenKeyboard.isSupported && Event.current.type == EventType.Repaint) { GUI.FocusControl("ReaderID"); focusId = false; }
        Fill(393, 484, 612, 2, GUI.GetNameOfFocusedControl() == "ReaderID" ? Red : BrassInk);
        Face(Copy.rules, new Rect(393, 490, 640, 34), 17, Petrol);
        Face(formError ?? (oldChapter ? Copy.retired : Copy.dedication), new Rect(250, 520, 780, 38), 18,
            formError == null ? Blue : Berry, TextAnchor.MiddleCenter, true);
        if (Flag(new Rect(486, 565, 308, 55), Copy.confirm, true, 21, Berry)) ConfirmReader();
    }
}
