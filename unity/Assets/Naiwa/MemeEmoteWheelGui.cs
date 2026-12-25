// Module responsibility: raw keyboard/pointer input reading and pure IMGUI rendering
// for the Naiwa meme emote HUD badge and 6-spoke wheel in 1280x720 virtual space.
// All emote rules, timers, view-model formatting, and bone poses live in MemeEmoteController.

using System;
using OpenCampus.Embodiment;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenCampus.Naiwa
{
    /// <summary>
    /// Pure IMGUI view and raw input reader for the 6-spoke Naiwa meme emote wheel.
    /// Renders precomputed slot view models from <see cref="MemeEmoteController"/> in a
    /// 1280x720 virtual canvas matching <see cref="Paper.font"/> and the warm cream/navy/berry palette.
    /// <example>
    /// <code>
    /// var controller = new MemeEmoteController();
    /// var wheelGui = new MemeEmoteWheelGui(controller);
    /// bool consumed = wheelGui.ProcessInput(Keyboard.current, Mouse.current);
    /// // Inside MonoBehaviour.OnGUI():
    /// wheelGui.OnGUI();
    /// </code>
    /// </example>
    /// </summary>
    public sealed class MemeEmoteWheelGui
    {
        public const float VirtualWidth = 1280f;
        public const float VirtualHeight = 720f;

        static readonly Color CreamColor = new Color32(0xFF, 0xFB, 0xED, 0xFF);
        static readonly Color NavyColor = new Color32(0x17, 0x34, 0x51, 0xFF);
        static readonly Color BerryColor = new Color32(0xAF, 0x33, 0x26, 0xFF);
        static readonly Color OchreColor = new Color32(0xBC, 0x89, 0x36, 0xFF);
        static readonly Color BackdropDimColor = new Color(0.09f, 0.20f, 0.32f, 0.54f);
        static readonly Color ShadowColor = new Color(0.09f, 0.14f, 0.22f, 0.28f);
        static readonly Color SubtleRuleColor = new Color(0.74f, 0.54f, 0.21f, 0.34f);

        public static readonly Rect DefaultHudBadgeRect = new(445f, 72f, 145f, 36f);
        static readonly Rect HeaderRect = new(364f, 54f, 552f, 76f);
        static readonly Rect CenterHubRect = new(526f, 274f, 228f, 92f);
        static readonly Rect ExpressionBarRect = new(182f, 512f, 916f, 88f);
        static readonly Rect CloseButtonRect = new(422f, 622f, 208f, 44f);
        static readonly Rect CancelButtonRect = new(650f, 622f, 208f, 44f);
        static readonly Rect CloseCenteredRect = new(536f, 622f, 208f, 44f);

        static readonly Rect[] SpokeRects =
        {
            new(220f, 152f, 286f, 84f),
            new(774f, 152f, 286f, 84f),
            new(182f, 278f, 286f, 84f),
            new(812f, 278f, 286f, 84f),
            new(220f, 404f, 286f, 84f),
            new(774f, 404f, 286f, 84f)
        };

        static readonly NaiwaExpressionMood[] ExpressionPillMoods =
        {
            NaiwaExpressionMood.Neutral,
            NaiwaExpressionMood.WinkTongue,
            NaiwaExpressionMood.PuffedAngry,
            NaiwaExpressionMood.BellyLaugh,
            NaiwaExpressionMood.ShockPanic,
            NaiwaExpressionMood.SideGlance,
            NaiwaExpressionMood.MartialFocus
        };

        static readonly Rect[] ExpressionPillRects =
        {
            new(200f, 548f, 118f, 40f),
            new(327f, 548f, 118f, 40f),
            new(454f, 548f, 118f, 40f),
            new(581f, 548f, 118f, 40f),
            new(708f, 548f, 118f, 40f),
            new(835f, 548f, 118f, 40f),
            new(962f, 548f, 118f, 40f)
        };

        readonly MemeEmoteController controller;
        readonly Rect hudBadgeRect;
        GUIStyle textStyle;
        Vector2 pointerVirtual = Vector2.negativeInfinity;
        Vector2 pointerDownVirtual = Vector2.negativeInfinity;
        bool pointerHeld;

        public MemeEmoteWheelGui(MemeEmoteController controller, Rect? hudBadgeRect = null)
        {
            this.controller = controller ?? throw new ArgumentNullException(nameof(controller));
            this.hudBadgeRect = hudBadgeRect ?? DefaultHudBadgeRect;
        }

        public bool IsOpen { get; private set; }
        public Rect HudBadgeRect => hudBadgeRect;
        public bool ConsumedInputThisFrame { get; private set; }

        public void Open() => IsOpen = true;
        public void Close() => IsOpen = false;
        public void Toggle() => IsOpen = !IsOpen;

        public bool IsPointerOverHudOrWheel(Vector2 screenPosition)
        {
            Vector2 local = ScreenToVirtual(screenPosition);
            if (hudBadgeRect.Contains(local))
            {
                return true;
            }

            if (!IsOpen)
            {
                return false;
            }

            return ContainsOpenWheelElement(local);
        }

        public bool ProcessInput(bool canInteract = true) =>
            ProcessInput(TouchDeck.Keys, TouchDeck.Pointer, canInteract);

        public bool ProcessInput(Keyboard keyboard, Mouse mouse, bool canInteract = true)
        {
            ConsumedInputThisFrame = false;

            if (!canInteract)
            {
                IsOpen = false;
                pointerHeld = false;
                pointerVirtual = Vector2.negativeInfinity;
                return false;
            }

            bool leftPressed = false;
            bool leftReleased = false;
            if (mouse != null)
            {
                pointerVirtual = ScreenToVirtual(mouse.position.ReadValue());
                pointerHeld = mouse.leftButton.isPressed;
                leftPressed = mouse.leftButton.wasPressedThisFrame;
                leftReleased = mouse.leftButton.wasReleasedThisFrame;
                if (leftPressed)
                {
                    pointerDownVirtual = pointerVirtual;
                }
            }
            else
            {
                pointerVirtual = Vector2.negativeInfinity;
                pointerHeld = false;
            }

            if (keyboard != null)
            {
                bool altHeld = keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed;
                if (altHeld)
                {
                    int quickDigit = ReadPressedSlotDigit(keyboard);
                    if (quickDigit > 0)
                    {
                        controller.Trigger(quickDigit);
                        IsOpen = false;
                        ConsumedInputThisFrame = true;
                        return true;
                    }
                }

                if (keyboard.zKey.wasPressedThisFrame)
                {
                    controller.CycleExpressionMood();
                    ConsumedInputThisFrame = true;
                    return true;
                }

                if (keyboard.xKey.wasPressedThisFrame)
                {
                    IsOpen = !IsOpen;
                    ConsumedInputThisFrame = true;
                    return true;
                }
            }

            if (Clicked(hudBadgeRect, leftReleased))
            {
                IsOpen = !IsOpen;
                ConsumedInputThisFrame = true;
                return true;
            }

            if (leftPressed && hudBadgeRect.Contains(pointerVirtual))
            {
                ConsumedInputThisFrame = true;
                return true;
            }

            if (!IsOpen)
            {
                return false;
            }

            if (keyboard != null)
            {
                if (keyboard.escapeKey.wasPressedThisFrame)
                {
                    IsOpen = false;
                    ConsumedInputThisFrame = true;
                    return true;
                }

                if (keyboard.digit0Key.wasPressedThisFrame || keyboard.numpad0Key.wasPressedThisFrame)
                {
                    controller.Cancel();
                    IsOpen = false;
                    ConsumedInputThisFrame = true;
                    return true;
                }

                int slotDigit = ReadPressedSlotDigit(keyboard);
                if (slotDigit > 0)
                {
                    controller.Trigger(slotDigit);
                    IsOpen = false;
                    ConsumedInputThisFrame = true;
                    return true;
                }
            }

            for (int i = 0; i < SpokeRects.Length; i++)
            {
                if (Clicked(SpokeRects[i], leftReleased))
                {
                    controller.Trigger(i + 1);
                    IsOpen = false;
                    ConsumedInputThisFrame = true;
                    return true;
                }
            }

            for (int i = 0; i < ExpressionPillRects.Length; i++)
            {
                if (Clicked(ExpressionPillRects[i], leftReleased))
                {
                    controller.SetExpressionMood(ExpressionPillMoods[i]);
                    ConsumedInputThisFrame = true;
                    return true;
                }
            }

            Rect closeRect = controller.HasActiveEmote ? CloseButtonRect : CloseCenteredRect;
            if (Clicked(closeRect, leftReleased))
            {
                IsOpen = false;
                ConsumedInputThisFrame = true;
                return true;
            }

            if (controller.HasActiveEmote && Clicked(CancelButtonRect, leftReleased))
            {
                controller.Cancel();
                IsOpen = false;
                ConsumedInputThisFrame = true;
                return true;
            }

            if (leftReleased && !ContainsOpenWheelElement(pointerVirtual))
            {
                IsOpen = false;
                ConsumedInputThisFrame = true;
                return true;
            }

            if (leftPressed || pointerHeld || leftReleased)
            {
                ConsumedInputThisFrame = true;
                return true;
            }

            return false;
        }

        public void OnGUI(bool drawHudBadge = true)
        {
            if (Event.current != null && Event.current.type != EventType.Repaint)
            {
                return;
            }

            ComputeVirtualViewport(out Vector2 offset, out float scale);
            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            GUI.matrix = Matrix4x4.TRS(new Vector3(offset.x, offset.y, 0f), Quaternion.identity, Vector3.one * scale);
            try
            {
                DrawInScaledSpace(drawHudBadge, offset, scale);
            }
            finally
            {
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
            }
        }

        public void DrawInScaledSpace(bool drawHudBadge = true)
        {
            if (Event.current != null && Event.current.type != EventType.Repaint)
            {
                return;
            }

            ComputeVirtualViewport(out Vector2 offset, out float scale);
            Color previousColor = GUI.color;
            try
            {
                DrawInScaledSpace(drawHudBadge, offset, scale);
            }
            finally
            {
                GUI.color = previousColor;
            }
        }

        void DrawInScaledSpace(bool drawHudBadge, Vector2 offset, float scale)
        {
            EnsureStyle();

            if (drawHudBadge)
            {
                DrawHudBadge();
            }

            if (!IsOpen)
            {
                return;
            }

            Rect fullBackdrop = new(-offset.x / scale, -offset.y / scale, Screen.width / scale, Screen.height / scale);
            FillRect(fullBackdrop, BackdropDimColor);

            DrawHeaderCard();
            DrawCenterHub();

            var slots = controller.Slots;
            int count = slots.Count < SpokeRects.Length ? slots.Count : SpokeRects.Length;
            for (int i = 0; i < count; i++)
            {
                DrawSpokeCard(SpokeRects[i], slots[i]);
            }

            DrawExpressionBar();

            if (controller.HasActiveEmote)
            {
                DrawActionButton(CloseButtonRect, controller.CloseButtonLabel, false);
                DrawActionButton(CancelButtonRect, controller.CancelButtonLabel, true);
            }
            else
            {
                DrawActionButton(CloseCenteredRect, controller.CloseButtonLabel, false);
            }
        }

        void DrawHudBadge()
        {
            bool hovered = hudBadgeRect.Contains(pointerVirtual);
            bool pressed = pointerHeld && hovered && hudBadgeRect.Contains(pointerDownVirtual);
            bool hasManualExpression = controller.ManualExpressionMood != NaiwaExpressionMood.Neutral;
            bool highlighted = IsOpen || controller.HasActiveEmote || hasManualExpression || hovered;

            Rect card = hudBadgeRect;
            if (pressed)
            {
                card.y += 1.5f;
            }

            FillRect(new Rect(card.x + 2f, card.y + 3f, card.width, card.height), ShadowColor);
            Color background = pressed ? BerryColor : highlighted ? NavyColor : CreamColor;
            Color accent = controller.HasActiveEmote || hasManualExpression ? BerryColor : OchreColor;
            Color labelColor = pressed || highlighted ? CreamColor : NavyColor;

            FillRect(card, background);
            FillRect(new Rect(card.x, card.y, 5f, card.height), accent);

            string label = TouchDeck.Enabled ? controller.HudBadgeTouchText : controller.HudBadgeText;
            DrawText(label, new Rect(card.x + 8f, card.y, card.width - 12f, card.height), 15, labelColor, TextAnchor.MiddleCenter);
        }

        void DrawHeaderCard()
        {
            FillRect(new Rect(HeaderRect.x + 3f, HeaderRect.y + 4f, HeaderRect.width, HeaderRect.height), ShadowColor);
            FillRect(HeaderRect, CreamColor);
            FillRect(new Rect(HeaderRect.x, HeaderRect.y, 8f, HeaderRect.height), BerryColor);
            FillRect(new Rect(HeaderRect.xMax - 6f, HeaderRect.y, 6f, HeaderRect.height), OchreColor);
            FillRect(new Rect(HeaderRect.x + 24f, HeaderRect.y + 48f, HeaderRect.width - 48f, 1.5f), SubtleRuleColor);

            DrawText(
                controller.WheelTitle,
                new Rect(HeaderRect.x + 20f, HeaderRect.y + 8f, HeaderRect.width - 40f, 36f),
                24,
                NavyColor,
                TextAnchor.MiddleCenter);

            DrawText(
                controller.WheelSubtitle,
                new Rect(HeaderRect.x + 20f, HeaderRect.y + 50f, HeaderRect.width - 40f, 24f),
                14,
                BerryColor,
                TextAnchor.MiddleCenter);
        }

        void DrawCenterHub()
        {
            FillRect(new Rect(CenterHubRect.x + 3f, CenterHubRect.y + 4f, CenterHubRect.width, CenterHubRect.height), ShadowColor);
            Color hubBack = controller.HasActiveEmote ? NavyColor : CreamColor;
            Color hubTitle = controller.HasActiveEmote ? CreamColor : NavyColor;
            Color hubHint = controller.HasActiveEmote ? OchreColor : BerryColor;

            FillRect(CenterHubRect, hubBack);
            FillRect(new Rect(CenterHubRect.x, CenterHubRect.y, CenterHubRect.width, 5f), OchreColor);
            FillRect(new Rect(CenterHubRect.x, CenterHubRect.yMax - 4f, CenterHubRect.width, 4f), BerryColor);

            DrawText(
                controller.CenterSummaryText,
                new Rect(CenterHubRect.x + 12f, CenterHubRect.y + 14f, CenterHubRect.width - 24f, 36f),
                17,
                hubTitle,
                TextAnchor.MiddleCenter);

            DrawText(
                controller.InterruptHint,
                new Rect(CenterHubRect.x + 10f, CenterHubRect.y + 52f, CenterHubRect.width - 20f, 30f),
                12,
                hubHint,
                TextAnchor.MiddleCenter);
        }

        void DrawSpokeCard(Rect rect, MemeEmoteSlotView slot)
        {
            bool hovered = rect.Contains(pointerVirtual);
            bool pressed = pointerHeld && hovered && rect.Contains(pointerDownVirtual);
            Rect card = rect;
            if (pressed)
            {
                card.y += 2f;
            }

            FillRect(new Rect(card.x + 3f, card.y + 4f, card.width, card.height), ShadowColor);

            bool activeOrHovered = slot.IsActive || hovered;
            Color background = pressed ? BerryColor : slot.IsActive ? NavyColor : hovered ? NavyColor : CreamColor;
            Color primaryInk = pressed || activeOrHovered ? CreamColor : NavyColor;
            Color secondaryInk = pressed ? CreamColor : activeOrHovered ? OchreColor : BerryColor;
            Color stripeColor = slot.IsActive ? BerryColor : OchreColor;
            Color pillBack = pressed ? NavyColor : slot.IsActive ? BerryColor : OchreColor;

            FillRect(card, background);
            FillRect(new Rect(card.x, card.y, 7f, card.height), stripeColor);

            Rect keyPill = new(card.x + 16f, card.y + 14f, 34f, 30f);
            FillRect(keyPill, pillBack);
            DrawText(slot.NumberKeyLabel, keyPill, 17, CreamColor, TextAnchor.MiddleCenter);

            DrawText(
                slot.QuickHotkeyLabel,
                new Rect(card.x + 14f, card.y + 50f, 44f, 22f),
                11,
                secondaryInk,
                TextAnchor.MiddleCenter);

            DrawText(
                slot.Title,
                new Rect(card.x + 62f, card.y + 12f, card.width - 74f, 32f),
                19,
                primaryInk,
                TextAnchor.MiddleLeft);

            DrawText(
                slot.Subtitle,
                new Rect(card.x + 62f, card.y + 46f, card.width - 70f, 26f),
                12,
                secondaryInk,
                TextAnchor.MiddleLeft);

            if (slot.IsActive)
            {
                Rect activeBadge = new(card.xMax - 58f, card.y + 8f, 48f, 20f);
                FillRect(activeBadge, BerryColor);
                DrawText(slot.ActiveLabel, activeBadge, 11, CreamColor, TextAnchor.MiddleCenter);
            }
        }

        void DrawExpressionBar()
        {
            FillRect(new Rect(ExpressionBarRect.x + 3f, ExpressionBarRect.y + 4f, ExpressionBarRect.width, ExpressionBarRect.height), ShadowColor);
            FillRect(ExpressionBarRect, CreamColor);
            FillRect(new Rect(ExpressionBarRect.x, ExpressionBarRect.y, 7f, ExpressionBarRect.height), OchreColor);
            FillRect(new Rect(ExpressionBarRect.xMax - 5f, ExpressionBarRect.y, 5f, ExpressionBarRect.height), BerryColor);
            FillRect(new Rect(ExpressionBarRect.x + 18f, ExpressionBarRect.y + 30f, ExpressionBarRect.width - 36f, 1.5f), SubtleRuleColor);

            DrawText(
                controller.ExpressionBarTitle,
                new Rect(ExpressionBarRect.x + 20f, ExpressionBarRect.y + 4f, 260f, 24f),
                15,
                NavyColor,
                TextAnchor.MiddleLeft);

            DrawText(
                controller.ExpressionHotkeyHint,
                new Rect(ExpressionBarRect.xMax - 280f, ExpressionBarRect.y + 4f, 260f, 24f),
                13,
                BerryColor,
                TextAnchor.MiddleRight);

            NaiwaExpressionMood manualMood = controller.ManualExpressionMood;
            NaiwaExpressionMood effectiveMood = controller.EffectiveExpressionMood;

            for (int i = 0; i < ExpressionPillRects.Length; i++)
            {
                Rect rect = ExpressionPillRects[i];
                NaiwaExpressionMood mood = ExpressionPillMoods[i];
                bool hovered = rect.Contains(pointerVirtual);
                bool pressed = pointerHeld && hovered && rect.Contains(pointerDownVirtual);
                bool isSelected = manualMood == mood || (manualMood == NaiwaExpressionMood.Neutral && effectiveMood == mood);

                Rect pill = rect;
                if (pressed)
                {
                    pill.y += 1.5f;
                }

                Color pillBack = pressed
                    ? BerryColor
                    : isSelected
                        ? BerryColor
                        : hovered
                            ? NavyColor
                            : new Color32(0xF3, 0xEC, 0xD8, 0xFF);
                Color pillInk = pressed || isSelected || hovered ? CreamColor : NavyColor;
                Color pillTopEdge = isSelected ? OchreColor : hovered ? OchreColor : SubtleRuleColor;

                FillRect(pill, pillBack);
                FillRect(new Rect(pill.x, pill.y, pill.width, 3f), pillTopEdge);
                DrawText(controller.GetExpressionLabel(mood), pill, 14, pillInk, TextAnchor.MiddleCenter);
            }
        }

        void DrawActionButton(Rect rect, string label, bool accentBerry)
        {
            bool hovered = rect.Contains(pointerVirtual);
            bool pressed = pointerHeld && hovered && rect.Contains(pointerDownVirtual);
            Rect button = rect;
            if (pressed)
            {
                button.y += 2f;
            }

            FillRect(new Rect(button.x + 2f, button.y + 3f, button.width, button.height), ShadowColor);
            Color background = pressed ? BerryColor : hovered ? NavyColor : CreamColor;
            Color ink = pressed || hovered ? CreamColor : NavyColor;
            Color edge = accentBerry ? BerryColor : OchreColor;

            FillRect(button, background);
            FillRect(new Rect(button.x, button.y, 5f, button.height), edge);
            DrawText(label, button, 16, ink, TextAnchor.MiddleCenter);
        }

        void EnsureStyle()
        {
            if (textStyle == null)
            {
                textStyle = new GUIStyle(GUI.skin.label)
                {
                    font = Paper.font,
                    richText = false,
                    wordWrap = false,
                    padding = new RectOffset(),
                    margin = new RectOffset()
                };
            }
            else if (textStyle.font != Paper.font && Paper.font != null)
            {
                textStyle.font = Paper.font;
            }
        }

        static void FillRect(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void DrawText(string text, Rect rect, int fontSize, Color color, TextAnchor alignment)
        {
            textStyle.fontSize = fontSize;
            textStyle.alignment = alignment;
            textStyle.normal.textColor = color;
            GUI.Label(rect, text, textStyle);
        }

        bool Clicked(Rect rect, bool leftReleased) =>
            leftReleased && rect.Contains(pointerVirtual) && rect.Contains(pointerDownVirtual);

        static bool ContainsOpenWheelElement(Vector2 point)
        {
            if (HeaderRect.Contains(point) ||
                CenterHubRect.Contains(point) ||
                ExpressionBarRect.Contains(point) ||
                CloseButtonRect.Contains(point) ||
                CancelButtonRect.Contains(point) ||
                CloseCenteredRect.Contains(point))
            {
                return true;
            }

            for (int i = 0; i < SpokeRects.Length; i++)
            {
                if (SpokeRects[i].Contains(point))
                {
                    return true;
                }
            }

            for (int i = 0; i < ExpressionPillRects.Length; i++)
            {
                if (ExpressionPillRects[i].Contains(point))
                {
                    return true;
                }
            }

            return false;
        }

        static int ReadPressedSlotDigit(Keyboard keyboard)
        {
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) return 1;
            if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) return 2;
            if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) return 3;
            if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) return 4;
            if (keyboard.digit5Key.wasPressedThisFrame || keyboard.numpad5Key.wasPressedThisFrame) return 5;
            if (keyboard.digit6Key.wasPressedThisFrame || keyboard.numpad6Key.wasPressedThisFrame) return 6;
            return 0;
        }

        static void ComputeVirtualViewport(out Vector2 offset, out float scale)
        {
            offset = PaperViewport.Offset;
            scale = PaperViewport.Scale;
        }

        static Vector2 ScreenToVirtual(Vector2 screenPosition) => PaperViewport.Local(screenPosition);
    }
}
