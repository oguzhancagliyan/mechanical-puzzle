#if INTERLOCK_QA
using System.Collections;
using System.IO;
using UnityEngine;

// Automated QA & deterministic showcase probe (active ONLY in Simulator QA builds when INTERLOCK_QA is defined).
// Reads command file from Application.persistentDataPath/qa_cmd.txt:
//   - "shots" : captures clean museum screenshots of all loaded artifacts (hero, orbit, mid-discovery, solved)
//   - "video" : performs an uncut human-paced 42-second discovery + inspection + solve + reassemble showcase
public class ConceptProbe : MonoBehaviour
{
    ConceptGame game;

    void Start()
    {
        game = GetComponent<ConceptGame>();
        if (game != null) StartCoroutine(RunIfRequested());
    }

    IEnumerator RunIfRequested()
    {
        yield return new WaitForSeconds(0.6f);
        string cmdFile = Path.Combine(Application.persistentDataPath, "qa_cmd.txt");
        if (!File.Exists(cmdFile)) yield break;
        string cmd = File.ReadAllText(cmdFile).Trim();
        string outDir = Path.Combine(Application.persistentDataPath, "shots");
        Directory.CreateDirectory(outDir);

        if (cmd == "shots")
        {
            for (int i = 0; i < game.ArtifactCount; i++)
            {
                game.LoadArtifact(i);
                yield return new WaitForSeconds(0.35f);
                yield return Capture(outDir, $"a{i + 1}_01_hero.png");

                // Select first movable piece & show subtle hairline axis guide + hint
                game.PerformHint();
                yield return new WaitForSeconds(0.30f);
                yield return Capture(outDir, $"a{i + 1}_02_selected.png");

                // Execute 3 genuine optimal moves (partial parks / discovery state)
                for (int s = 0; s < 3; s++)
                {
                    game.ExecuteOptimalStep();
                    yield return new WaitForSeconds(0.38f);
                }
                game.Studio.SetCameraAngles(124f, 22f, 0.96f, true);
                yield return new WaitForSeconds(0.30f);
                yield return Capture(outDir, $"a{i + 1}_03_mid_discovery.png");

                // Solve remaining steps to unlock placard
                int guard = 0;
                while (!game.MotionState.Won && guard++ < 28)
                {
                    game.ExecuteOptimalStep();
                    yield return new WaitForSeconds(0.18f);
                }
                yield return new WaitForSeconds(0.55f);
                game.Studio.SetCameraAngles(40f, 26f, 1.0f, true);
                yield return new WaitForSeconds(0.25f);
                yield return Capture(outDir, $"a{i + 1}_04_unlocked.png");
            }
            File.WriteAllText(Path.Combine(Application.persistentDataPath, "qa_done.txt"), "ok");
        }
        else if (cmd == "video")
        {
            // Uncut ~45-second real gameplay showcase across artifacts:
            // Inspect orbit -> test fixed housing -> deliberate partial moves -> extraction -> unlock -> reassemble -> showcase Artifact II & III
            game.LoadArtifact(0);
            yield return new WaitForSeconds(1.2f);

            // Smooth inspection orbit around Watchmaker's Lock
            for (float t = 0; t < 3.4f; t += Time.deltaTime)
            {
                game.Studio.OrbitDrag(new Vector2(210f * Time.deltaTime, -18f * Time.deltaTime));
                yield return null;
            }
            game.Studio.ReleaseOrbit();
            yield return new WaitForSeconds(0.7f);

            // Step through Watchmaker's Lock deliberately with human pacing
            int guard = 0;
            while (!game.MotionState.Won && guard++ < 25)
            {
                game.PerformHint();
                yield return new WaitForSeconds(0.55f);
                game.ExecuteOptimalStep();
                yield return new WaitForSeconds(1.15f);
                if (guard == 3 || guard == 7)
                {
                    for (float t = 0; t < 1.3f; t += Time.deltaTime)
                    {
                        game.Studio.OrbitDrag(new Vector2(-175f * Time.deltaTime, 22f * Time.deltaTime));
                        yield return null;
                    }
                    game.Studio.ReleaseOrbit();
                    yield return new WaitForSeconds(0.45f);
                }
            }
            yield return new WaitForSeconds(2.4f);

            // Reverse mechanical reassembly!
            game.StartReassemble();
            yield return new WaitForSeconds(3.6f);

            // Show Artifact II (Secret Box) if present
            if (game.ArtifactCount > 1)
            {
                game.LoadArtifact(1);
                yield return new WaitForSeconds(1.0f);
                for (float t = 0; t < 2.2f; t += Time.deltaTime)
                {
                    game.Studio.OrbitDrag(new Vector2(180f * Time.deltaTime, 12f * Time.deltaTime));
                    yield return null;
                }
                for (int s = 0; s < 4; s++)
                {
                    game.ExecuteOptimalStep();
                    yield return new WaitForSeconds(0.95f);
                }
            }

            // Show Artifact III (Ancient Seal) if present
            if (game.ArtifactCount > 2)
            {
                game.LoadArtifact(2);
                yield return new WaitForSeconds(1.0f);
                for (float t = 0; t < 2.2f; t += Time.deltaTime)
                {
                    game.Studio.OrbitDrag(new Vector2(-180f * Time.deltaTime, -10f * Time.deltaTime));
                    yield return null;
                }
                for (int s = 0; s < 4; s++)
                {
                    game.ExecuteOptimalStep();
                    yield return new WaitForSeconds(0.95f);
                }
            }
            yield return new WaitForSeconds(1.2f);
            File.WriteAllText(Path.Combine(Application.persistentDataPath, "qa_done.txt"), "video_ok");
        }
    }

    IEnumerator Capture(string dir, string name)
    {
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(dir, name), tex.EncodeToPNG());
        Destroy(tex);
    }
}
#endif
