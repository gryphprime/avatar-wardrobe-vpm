using System;
using NUnit.Framework;
using UnityEngine;

namespace OutfitToggleGenerator
{
    // Restarting Unity between Looks when memory runs high, and picking the queue back up.
    public sealed class UploadResumeTests
    {
        [Test] public void AutomaticLimitScalesWithMemoryAndStaysInRange()
        {
            Assert.AreEqual(28, WardrobeUploadResume.AutoLimitGb(64 * 1024));
            Assert.AreEqual(28, WardrobeUploadResume.AutoLimitGb(128 * 1024));
            Assert.AreEqual(14, WardrobeUploadResume.AutoLimitGb(32 * 1024));
            Assert.AreEqual(8, WardrobeUploadResume.AutoLimitGb(16 * 1024));
            Assert.AreEqual(8, WardrobeUploadResume.AutoLimitGb(4 * 1024));
        }

        [Test] public void AConfiguredLimitIsRespectedButNeverBelowTheFloor()
        {
            Assert.AreEqual(20, WardrobeUploadResume.EffectiveLimitGb(20));
            Assert.AreEqual(WardrobeUploadResume.MinLimitGb, WardrobeUploadResume.EffectiveLimitGb(1));
            Assert.AreEqual(WardrobeUploadResume.AutoLimitGb(SystemInfo.systemMemorySize), WardrobeUploadResume.EffectiveLimitGb(0));
        }

        [Test] public void RestartsOnlyAboveTheLimitAfterAFinishedLook()
        {
            Assert.IsTrue(WardrobeUploadResume.ShouldRestart(30, 28, 1, 0, false));
            Assert.IsTrue(WardrobeUploadResume.ShouldRestart(28, 28, 3, 2, false));
            Assert.IsFalse(WardrobeUploadResume.ShouldRestart(27.9, 28, 3, 0, false), "under the limit");
            // A fresh editor already over the limit must not restart in a loop.
            Assert.IsFalse(WardrobeUploadResume.ShouldRestart(40, 28, 0, 0, false), "nothing finished yet");
            Assert.IsFalse(WardrobeUploadResume.ShouldRestart(40, 28, 1, WardrobeUploadResume.MaxRestartsPerRun, false), "restart cap");
            Assert.IsFalse(WardrobeUploadResume.ShouldRestart(40, 28, 1, 0, true), "batch mode has no window to reopen");
        }

        [Test] public void ALookThatWasUploadingIsDoneOnlyIfItsStampMoved()
        {
            Assert.IsTrue(WardrobeUploadResume.InFlightFinished("2026-12-01 03:10", "2026-12-01 03:56"));
            Assert.IsTrue(WardrobeUploadResume.InFlightFinished("", "2026-12-01 03:56"), "first upload ever");
            Assert.IsFalse(WardrobeUploadResume.InFlightFinished("2026-12-01 03:10", "2026-12-01 03:10"));
            Assert.IsFalse(WardrobeUploadResume.InFlightFinished("", ""), "never uploaded");
            Assert.IsFalse(WardrobeUploadResume.InFlightFinished("2026-12-01 03:10", ""));
        }

        [Test] public void OnlyAFreshQueueWithLooksLeftResumes()
        {
            var now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
            var run = new WardrobeUploadResume.Run { beatUtcTicks = now.AddMinutes(-2).Ticks };
            Assert.IsFalse(WardrobeUploadResume.ShouldResume(run, now), "nothing left");
            run.pending.Add("a");
            Assert.IsTrue(WardrobeUploadResume.ShouldResume(run, now));
            run.beatUtcTicks = now.AddMinutes(-(WardrobeUploadResume.StaleAfterMinutes + 1)).Ticks;
            Assert.IsFalse(WardrobeUploadResume.ShouldResume(run, now), "Unity opened by hand much later");
            Assert.IsFalse(WardrobeUploadResume.ShouldResume(null, now));
        }

        [Test] public void FinishingLooksMovesThemOutOfPendingInOrder()
        {
            var run = new WardrobeUploadResume.Run();
            run.ids.AddRange(new[] { "a", "b", "c" });
            run.pending.AddRange(run.ids);
            run.Start("a", "stamp-a");
            Assert.AreEqual("a", run.inFlight);
            run.Finish("a", "Alpha", true, "");
            Assert.AreEqual("", run.inFlight);
            run.Start("b", "");
            run.Finish("b", "Beta", false, "Beta: no thumbnail");
            CollectionAssert.AreEqual(new[] { "c" }, run.pending);
            CollectionAssert.AreEqual(new[] { "a" }, run.uploadedIds);
            CollectionAssert.AreEqual(new[] { "b" }, run.failedIds);
            StringAssert.Contains("Uploaded 1 preset: Alpha.", WardrobeUploadResume.ResumedSummary(run));
            StringAssert.Contains("Beta: no thumbnail", WardrobeUploadResume.ResumedSummary(run));
        }

        [Test] public void TheQueueSurvivesASaveAndLoad()
        {
            var run = new WardrobeUploadResume.Run { job = "job1", limitGb = 24, restarts = 2, restartPlanned = true, avatarIdentity = "id1", scenePath = "Assets/x.unity" };
            run.ids.AddRange(new[] { "a", "b" });
            run.pending.Add("b");
            run.uploadedNames.Add("Alpha");
            var copy = JsonUtility.FromJson<WardrobeUploadResume.Run>(JsonUtility.ToJson(run));
            Assert.AreEqual("job1", copy.job);
            Assert.AreEqual(24, copy.limitGb);
            Assert.AreEqual(2, copy.restarts);
            Assert.IsTrue(copy.restartPlanned);
            Assert.AreEqual("id1", copy.avatarIdentity);
            CollectionAssert.AreEqual(new[] { "b" }, copy.pending);
            CollectionAssert.AreEqual(new[] { "Alpha" }, copy.uploadedNames);
        }

        [Test] public void TheEditorFootprintIsReadable()
        {
            Assert.Greater(WardrobeUploadResume.FootprintGb(), 0.1);
        }

        [Test] public void RelaunchHelpersWaitForTheEditorAndClearItsLock()
        {
            StringAssert.Contains("kill -0", WardrobeUploadResume.MacScript);
            StringAssert.Contains("UnityLockfile", WardrobeUploadResume.MacScript);
            StringAssert.Contains("open -n -a", WardrobeUploadResume.MacScript);
            StringAssert.Contains("tasklist", WardrobeUploadResume.WindowsScript);
            StringAssert.Contains("UnityLockfile", WardrobeUploadResume.WindowsScript);
            StringAssert.Contains("-projectPath", WardrobeUploadResume.WindowsScript);
        }
    }
}
