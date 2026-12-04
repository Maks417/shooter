#nullable enable
using System.Globalization;
using Shooter.Game.Contracts;
using Shooter.Presentation.Session;
using UnityEngine;

namespace Shooter.Bootstrap
{
    /// <summary>
    /// Product player: while a match is playing and not paused, samples each frame's interval and the native
    /// FrameTimingManager CPU main thread, CPU render thread and GPU times, and every 10 s of play logs
    /// <c>SHOOTER_FRAME_SUMMARY tick=... session=... seconds=... frames=... fps=... frameMs=p50/p95/max mainMs=... renderMs=...
    /// gpuMs=... slowFrames=... ticks=... ticksPerFrame=... simMs=... allocBytesPerTick=... gc0=... poses=full/culled fxSkipped=...</c>
    /// (ADR-132: the simulation step time and catch-up rate, garbage collections, and the per-frame average of soldiers
    /// fully posed or culled and of hidden effects not stepped). Then <c>scope=% smoke=visible/near plumes=...</c>: the share of
    /// frames spent in a magnified scope (a second scene render), the smoke, dust and fire effects drawn and those within
    /// 6 m of the eye, and the burning-wreck plumes drawn, so a GPU-bound window names its cause. Ordinary play logs can then tell CPU from GPU stalls without a benchmark run (the
    /// benchmark gate aborts on the first slow frame). Diagnostic only: it never changes the simulation or rendering.
    /// </summary>
    public sealed class FrameTimingSummary : MonoBehaviour
    {
        public const float WindowSeconds = 10f;
        private readonly FrameTimingWindow window = new FrameTimingWindow(4096);
        private readonly FrameTiming[] latest = new FrameTiming[1];
        private FoundationEntry? authority;
        private bool timingEnabled;
        private bool playing;
        private ProductSessionView? view;
        private int gcAtWindowStart;
        private long fullPoses, culledPoses, deferredPoses, skippedFx, scopeFrames, visibleSmoke, nearSmoke, visiblePlumes;

        public static FrameTimingSummary Attach(FoundationEntry authority)
        {
            var summary = new GameObject("Frame timing summary").AddComponent<FrameTimingSummary>();
            summary.authority = authority;
            summary.timingEnabled = FrameTimingManager.IsFeatureEnabled();
            authority.StepCompleted += summary.OnStep;
            Debug.Log("SHOOTER_FRAME_SUMMARY_READY frameTiming=" + (summary.timingEnabled ? 1 : 0) + " windowSeconds=" + WindowSeconds);
            return summary;
        }

        private void OnDestroy()
        {
            if (authority != null) authority.StepCompleted -= OnStep;
        }

        // Ticks run inside FoundationEntry.Update; they count toward the window only while a match is playing.
        private void OnStep(uint tick, double milliseconds, long allocatedBytes)
        {
            if (playing) window.AddTick(milliseconds, allocatedBytes);
        }

        private void Update()
        {
            var session = authority != null && !authority.Failed ? authority.ProductSession : null;
            playing = session != null && session.Phase == GameMatchPhase.Playing && session.PauseState == SessionPauseState.Running;
            if (!playing)
            {
                // Menus, loading, pause and results are not gameplay frames; a partial window is dropped.
                ResetWindow();
                view = null;
                return;
            }
            // Looked up once per window: the shell creates one view per match.
            if (view == null && window.Frames == 0) view = FindAnyObjectByType<ProductSessionView>();
            var actors = view != null ? view.Actors : null;
            if (actors != null) { fullPoses += actors.LastFullPoseCount; culledPoses += actors.LastCulledPoseCount; deferredPoses += actors.LastDeferredPoseCount; }
            var fx = view != null ? view.FxPresenter : null;
            if (fx != null)
            {
                skippedFx += fx.LastSkippedSimulations;
                visibleSmoke += fx.LastVisibleSmoke; nearSmoke += fx.LastNearSmoke; visiblePlumes += fx.LastVisiblePlumes;
            }
            if (view != null && view.ScopeLensActive) scopeFrames++;

            double main = -1, render = -1, gpu = -1;
            if (timingEnabled)
            {
                // The latest native timings lag a few frames; over a 10 s window that only shifts which frames are counted.
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, latest) == 1)
                {
                    main = latest[0].cpuMainThreadFrameTime;
                    render = latest[0].cpuRenderThreadFrameTime;
                    gpu = latest[0].gpuFrameTime;
                }
            }
            window.Add(Time.unscaledDeltaTime * 1000.0, main, render, gpu);
            if (window.Seconds < WindowSeconds) return;
            // The session id matches the SHOOTER_SHELL screen=Playing line, which names the map and team size.
            int frames = System.Math.Max(1, window.Frames);
            Debug.Log("SHOOTER_FRAME_SUMMARY tick=" + authority!.CompletedTicks + " session=" + session!.AuthoritySessionId + " " + window.Summary()
                + " gc0=" + (System.GC.CollectionCount(0) - gcAtWindowStart)
                + " poses=" + Average(fullPoses, frames) + "/" + Average(culledPoses, frames) + "/" + Average(deferredPoses, frames)
                + " fxSkipped=" + Average(skippedFx, frames)
                + " scope=" + Average(scopeFrames * 100, frames)
                + " smoke=" + Average(visibleSmoke, frames) + "/" + Average(nearSmoke, frames)
                + " plumes=" + Average(visiblePlumes, frames));
            ResetWindow();
        }

        private void ResetWindow()
        {
            window.Reset();
            gcAtWindowStart = System.GC.CollectionCount(0);
            fullPoses = culledPoses = deferredPoses = skippedFx = scopeFrames = visibleSmoke = nearSmoke = visiblePlumes = 0;
        }

        private static string Average(long total, int frames) => (total / (double)frames).ToString("0.0", CultureInfo.InvariantCulture);
    }
}
