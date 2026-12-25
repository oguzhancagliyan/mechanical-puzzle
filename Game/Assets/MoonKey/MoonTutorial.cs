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
                    new TutStep(2, 0, -1, MoonLoc.T("Kırmızı sürgüyü aşağı çek", "Pull the red slider down")),
                    new TutStep(0, 0, -1, MoonLoc.T("Altın anahtarı çıkar", "Pull the golden key out"))
                };
                break;
            case "emanet":
                tutorialSteps = new[] {
                    new TutStep(2, 0, -1, MoonLoc.T("Sol çarkı sağa çevir", "Turn the left dial right")),
                    new TutStep(3, 0, -1, MoonLoc.T("Sağ çarkı hizala", "Align the right dial")),
                    new TutStep(4, 0,  1, MoonLoc.T("İnciyi sağ çarka geçir", "Pass the pearl to the right"))
                };
                break;
            case "nobet":
                tutorialSteps = new[] {
                    new TutStep(2, 0, -1, MoonLoc.T("Sol çark şu an serbest", "Left dial is free now")),
                    new TutStep(5, 0, -1, MoonLoc.T("Nöbet pimini sola kaydır", "Slide the watch pin left"))
                };
                break;
            case "iskele":
                tutorialSteps = new[] {
                    new TutStep(2, 0, -1, MoonLoc.T("Önce sol çarkı hizala", "Align the left dial first")),
                    new TutStep(3, 0, -1, MoonLoc.T("Sağ çarkı karşıya getir", "Bring the right dial across")),
                    new TutStep(5, 0,  1, MoonLoc.T("Köprüyü yukarı kapat", "Raise the transfer bridge"))
                };
                break;
            case "sedef":
                tutorialSteps = new[] {
                    new TutStep(5, 0,  1, MoonLoc.T("Pim sağdayken çarklar birlikte döner", "With pin right, dials turn together"))
                };
                break;
            case "yuva":
                tutorialSteps = new[] {
                    new TutStep(2, 0,  1, MoonLoc.T("Üst sürgüyü sağa kaydır", "Slide the top bar right")),
                    new TutStep(3, 0,  1, MoonLoc.T("Mavi pimi üst yuvaya it", "Push the blue pin into top pocket"))
                };
                break;
            case "civi":
                tutorialSteps = new[] {
                    new TutStep(2, 0, -1, MoonLoc.T("Derinlik pimini öne çek", "Pull the depth pin forward")),
                    new TutStep(3, 0, -1, MoonLoc.T("Yeşil pimi alt yuvaya indir", "Lower the green pin into pocket"))
                };
                break;
            case "soket":
                tutorialSteps = new[] {
                    new TutStep(3, 0,  1, MoonLoc.T("Mor pimi üst yuvaya kaldır", "Lift the violet pin up")),
                    new TutStep(0, 0, -1, MoonLoc.T("Anahtarı yarıya kadar sola çek", "Pull the key halfway left"))
                };
                break;
            case "gezgin":
                tutorialSteps = new[] {
                    new TutStep(4, 0, -1, MoonLoc.T("Turuncu mandalı sola çek", "Slide the amber latch left")),
                    new TutStep(3, 0, -1, MoonLoc.T("Mavi pimi alt yuvaya indir", "Lower the blue pin down")),
                    new TutStep(2, 0,  1, MoonLoc.T("Gezgin taşı sağa kaydır", "Slide the wandering stone right")),
                    new TutStep(2, 1,  1, MoonLoc.T("Şimdi aynı taşı yukarı yuvaya al", "Now slide it into the top pocket"))
                };
                break;
            case "kosegen":
                tutorialSteps = new[] {
                    new TutStep(2, 0, -1, MoonLoc.T("Zümrüt gezgini sola çek", "Slide the emerald stone left")),
                    new TutStep(3, 0,  1, MoonLoc.T("Safir gezgini sağa al", "Slide the sapphire stone right"))
                };
                break;
            case "derin":
                tutorialSteps = new[] {
                    new TutStep(4, 0, -1, MoonLoc.T("Turuncu mandalı sola çek", "Slide the amber latch left")),
                    new TutStep(3, 0, -1, MoonLoc.T("Mavi pimi alt yuvaya indir", "Lower the blue pin down")),
                    new TutStep(2, 0,  1, MoonLoc.T("Gezgini kemer penceresine kaydır", "Align stone with arch window")),
                    new TutStep(2, 1, -1, MoonLoc.T("Şimdi pencereden öne çek", "Now pull it forward"))
                };
                break;
            case "esik":
                tutorialSteps = new[] {
                    new TutStep(3, 0, -1, MoonLoc.T("Gezgin taşı sola çek", "Slide the wandering stone left")),
                    new TutStep(3, 1, -1, MoonLoc.T("Alt yuvaya indir", "Lower it into the pocket"))
                };
                break;
            case "galeri":
                tutorialSteps = new[] {
                    new TutStep(3, 0, -1, MoonLoc.T("Üst mandalı sola kaydır", "Slide the top latch left")),
                    new TutStep(2, 0,  1, MoonLoc.T("Dikey gezgini pencereye kaldır", "Lift vertical stone to window")),
                    new TutStep(2, 1, -1, MoonLoc.T("Şimdi yan pencereden öne çek", "Pull forward through side arch"))
                };
                break;
            case "makara":
                tutorialSteps = new[] {
                    new TutStep(4, 0,  1, MoonLoc.T("Alt mandalı sağa kaydır", "Slide the lower latch right")),
                    new TutStep(2, 0, -1, MoonLoc.T("Sol ağırlığı indir, sağ yükselir", "Lower left weight, right rises")),
                    new TutStep(0, 0, -1, MoonLoc.T("Anahtarı ortaya kadar çek", "Pull the key halfway"))
                };
                break;
            case "percin":
                tutorialSteps = new[] {
                    new TutStep(2, 0,  1, MoonLoc.T("Çift perçini arkaya doğru it", "Push the through-bolt backward")),
                    new TutStep(3, 0, -1, MoonLoc.T("Ön mandalı sola kaydır", "Slide the front latch left"))
                };
                break;
            case "halka":
                tutorialSteps = new[] {
                    new TutStep(3, 0, -1, MoonLoc.T("Arka ilmeği aşağı indir", "Lower the rear ring down")),
                    new TutStep(2, 0,  1, MoonLoc.T("Yatay halkayı geriye kaydır", "Slide the flat ring back")),
                    new TutStep(0, 0, -1, MoonLoc.T("Anahtarı yarıktan yarıya çek", "Draw the key halfway through"))
                };
                break;
            case "rasat":
                tutorialSteps = new[] {
                    new TutStep(4, 0,  1, MoonLoc.T("Derinlik gezginini pencereye kaydır", "Align depth stone with window")),
                    new TutStep(4, 1, -1, MoonLoc.T("Öne çek, sonra ağırlıkları dengele", "Pull forward, then balance weights"))
                };
                break;
            case "billur":
                tutorialSteps = new[] {
                    new TutStep(5, 0, -1, MoonLoc.T("Kehribar mandalı sola kaydır", "Slide the amber latch left")),
                    new TutStep(6, 0, -1, MoonLoc.T("Ametist derinlik pimini öne çek", "Pull the amethyst depth pin forward"))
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
