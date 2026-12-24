using System;
using UnityEngine;

// Reusable Interactive Guided Hand Onboarding ("MoonTutorial").
// For every mechanic-teaching level, highlights only the target piece with a
// smoothly gliding golden hand pointer and enforces the first 1-3 teaching moves
// so players learn by DOING — never a dismissible GIF popup.
public sealed partial class MoonGame
{
    readonly struct TutStep
    {
        public readonly int Piece, Slot, Dir;
        public readonly string Text;
        public TutStep(int piece, int slot, int dir, string text)
        {
            Piece = piece; Slot = slot; Dir = dir; Text = text;
        }
    }

    TutStep[] tutorialSteps;
    int tutorialIndex;
    float tutorialPulseUntil;

    bool TutorialActive => screen == ScreenKind.Play && !Won && modal == ModalKind.None
        && tutorialSteps != null && tutorialIndex < tutorialSteps.Length;

    void SetupTutorialForLevel()
    {
        tutorialSteps = null;
        tutorialIndex = 0;
        if (history.Count > 0) return;
        string key = Eco + "tut." + level.id;
        if (PlayerPrefs.GetInt(key, 0) == 1) return;

        switch (level.id)
        {
            case "dawn":
                tutorialSteps = new[] {
                    new TutStep(2, 0, -1, "Kırmızı sürgüyü aşağı çek"),
                    new TutStep(0, 0, -1, "Altın anahtarı çıkar")
                };
                break;
            case "emanet":
                tutorialSteps = new[] {
                    new TutStep(2, 0, -1, "Sol çarkı sağa çevir"),
                    new TutStep(3, 0, -1, "Sağ çarkı hizala"),
                    new TutStep(4, 0,  1, "İnciyi sağ çarka geçir")
                };
                break;
            case "nobet":
                tutorialSteps = new[] {
                    new TutStep(2, 0, -1, "Sol çark şu an serbest"),
                    new TutStep(5, 0, -1, "Nöbet pimini sola kaydır")
                };
                break;
            case "iskele":
                tutorialSteps = new[] {
                    new TutStep(2, 0, -1, "Önce sol çarkı hizala"),
                    new TutStep(3, 0, -1, "Sağ çarkı karşıya getir"),
                    new TutStep(5, 0,  1, "Köprüyü yukarı kapat")
                };
                break;
            case "sedef":
                tutorialSteps = new[] {
                    new TutStep(5, 0,  1, "Pim sağdayken çarklar birlikte döner")
                };
                break;
            case "yuva":
                tutorialSteps = new[] {
                    new TutStep(2, 0,  1, "Üst sürgüyü sağa kaydır"),
                    new TutStep(3, 0,  1, "Mavi pimi üst yuvaya it")
                };
                break;
            case "civi":
                tutorialSteps = new[] {
                    new TutStep(2, 0, -1, "Derinlik pimini öne çek"),
                    new TutStep(3, 0, -1, "Yeşil pimi alt yuvaya indir")
                };
                break;
            case "soket":
                tutorialSteps = new[] {
                    new TutStep(3, 0,  1, "Mor pimi üst yuvaya kaldır"),
                    new TutStep(0, 0, -1, "Anahtarı yarıya kadar sola çek")
                };
                break;
            case "gezgin":
                tutorialSteps = new[] {
                    new TutStep(4, 0, -1, "Turuncu mandalı sola çek"),
                    new TutStep(3, 0, -1, "Mavi pimi alt yuvaya indir"),
                    new TutStep(2, 0,  1, "Gezgin taşı sağa kaydır"),
                    new TutStep(2, 1,  1, "Şimdi aynı taşı yukarı yuvaya al")
                };
                break;
            case "kosegen":
                tutorialSteps = new[] {
                    new TutStep(2, 0, -1, "Zümrüt gezgini sola çek"),
                    new TutStep(3, 0,  1, "Safir gezgini sağa al")
                };
                break;
            case "derin":
                tutorialSteps = new[] {
                    new TutStep(4, 0, -1, "Turuncu mandalı sola çek"),
                    new TutStep(3, 0, -1, "Mavi pimi alt yuvaya indir"),
                    new TutStep(2, 0,  1, "Gezgini kemer penceresine kaydır"),
                    new TutStep(2, 1, -1, "Şimdi pencereden öne çek")
                };
                break;
            case "esik":
                tutorialSteps = new[] {
                    new TutStep(3, 0, -1, "Gezgin taşı sola çek"),
                    new TutStep(3, 1, -1, "Alt yuvaya indir")
                };
                break;
            case "galeri":
                tutorialSteps = new[] {
                    new TutStep(3, 0, -1, "Üst mandalı sola kaydır"),
                    new TutStep(2, 0,  1, "Dikey gezgini pencereye kaldır"),
                    new TutStep(2, 1, -1, "Şimdi yan pencereden öne çek")
                };
                break;
            case "makara":
                tutorialSteps = new[] {
                    new TutStep(4, 0,  1, "Alt mandalı sağa kaydır"),
                    new TutStep(2, 0, -1, "Sol ağırlığı indir, sağ yükselir"),
                    new TutStep(0, 0, -1, "Anahtarı ortaya kadar çek")
                };
                break;
            case "percin":
                tutorialSteps = new[] {
                    new TutStep(2, 0,  1, "Çift perçini arkaya doğru it"),
                    new TutStep(3, 0, -1, "Ön mandalı sola kaydır")
                };
                break;
            case "halka":
                tutorialSteps = new[] {
                    new TutStep(3, 0, -1, "Arka ilmeği aşağı indir"),
                    new TutStep(2, 0,  1, "Yatay halkayı geriye kaydır"),
                    new TutStep(0, 0, -1, "Anahtarı yarıktan yarıya çek")
                };
                break;
            case "rasat":
                tutorialSteps = new[] {
                    new TutStep(4, 0,  1, "Derinlik gezginini pencereye kaydır"),
                    new TutStep(4, 1, -1, "Öne çek, sonra ağırlıkları dengele")
                };
                break;
        }

        if (TutorialActive)
        {
            selected = tutorialSteps[0].Piece;
        }
    }

    bool TutorialBlocksPiece(int pieceIdx)
    {
        if (!TutorialActive) return false;
        var step = tutorialSteps[tutorialIndex];
        if (pieceIdx == step.Piece) return false;
        // Gently focus the guided piece instead of letting players get lost on teaching step
        selected = step.Piece;
        tutorialPulseUntil = Time.unscaledTime + .55f;
        Status(step.Text);
        Play(pick, .35f, 1f);
        return true;
    }

    void TutorialOnMoveCommitted(int movedPiece)
    {
        if (!TutorialActive) return;
        var step = tutorialSteps[tutorialIndex];
        if (movedPiece == step.Piece)
        {
            tutorialIndex++;
            if (tutorialIndex >= tutorialSteps.Length)
            {
                PlayerPrefs.SetInt(Eco + "tut." + level.id, 1);
                PlayerPrefs.Save();
                tutorialSteps = null;
            }
            else
            {
                selected = tutorialSteps[tutorialIndex].Piece;
            }
        }
    }

    void DrawTutorialOverlay()
    {
        if (!TutorialActive || animating >= 0 || held) return;
        var step = tutorialSteps[tutorialIndex];
        if (step.Piece < 0 || step.Piece >= bodies.Count) return;

        // Top compact teaching pill (3-5 words + step dots)
        bool pulsed = Time.unscaledTime < tutorialPulseUntil;
        var banner = new Rect(mid - 152, top + 176, 304, 34);
        Box(new Rect(banner.x - 1, banner.y - 1, banner.width + 2, banner.height + 2), pulsed ? white : gold, 17);
        Box(banner, new Color(.07f, .05f, .18f, .92f), 16);
        int nSteps = tutorialSteps.Length;
        for (int s = 0; s < nSteps; s++)
        {
            float dx = banner.x + 16 + s * 10;
            Dot(new Vector2(dx, banner.center.y), s == tutorialIndex ? 3.5f : 2.3f, s <= tutorialIndex ? gold : hair);
        }
        float txtX = banner.x + 18 + nSteps * 10;
        Label(txtX, banner.y, banner.width - (txtX - banner.x) - 10, banner.height, step.Text, 13, white);

        // Smooth animated golden guided hand gliding from target piece to target arrow!
        if (selected != step.Piece) selected = step.Piece;
        if (!VisibleArrow(step.Dir, step.Slot)) return;

        var pieceCenter = GuiPoint(lens.WorldToScreenPoint(bodies[step.Piece].bounds.center));
        var arrowPos = ArrowPosition(step.Dir, step.Slot);
        float cycle = Mathf.Repeat(Time.unscaledTime * .82f, 1f);
        float ease = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(cycle * 1.25f));
        var handPos = Vector2.Lerp(pieceCenter, arrowPos, ease);
        float fade = cycle > .84f ? Mathf.Clamp01((1f - cycle) / .16f) : Mathf.Clamp01(cycle / .12f);

        // Luminous ripple ring around destination arrow
        float ripple = Mathf.Repeat(Time.unscaledTime * 1.3f, 1f);
        Arc(arrowPos, 18f + ripple * 18f, 0, 360, 2f, new Color(1, .86f, .46f, (1f - ripple) * .75f));

        // Soft trail line from piece to current hand position
        Stroke(pieceCenter, handPos, 3f, new Color(1, .84f, .45f, .35f * fade));

        // Crisp stylized pointer-hand badge (glowing fingertip + palm silhouette)
        var hc = handPos + new Vector2(0, 6);
        Dot(handPos, 11f, new Color(1, .84f, .45f, .28f * fade));
        Dot(handPos, 6.5f, new Color(1, .97f, .86f, fade));
        // Stylized golden finger + palm capsule
        Stroke(handPos + new Vector2(0, 4), hc + new Vector2(2, 18), 7f, new Color(1, .95f, .82f, fade));
        Box(new Rect(hc.x - 6, hc.y + 11, 18, 16), new Color(1, .90f, .64f, fade), 7);
        Box(new Rect(hc.x - 4, hc.y + 13, 14, 12), new Color(.14f, .10f, .26f, fade), 5);
        Dot(hc + new Vector2(3, 19), 2.8f, new Color(1, .84f, .45f, fade));
    }
}
