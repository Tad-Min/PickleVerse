#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace PickleVerse.Testing.CiRunner
{
    /// <summary>
    /// Build method for game-ci/unity-builder in the CI job "Unity EditMode tests": runs the EditMode suite in this
    /// editor process and writes the NUnit result file given by -pkvTestResults. unity-builder is used because it
    /// activates the personal license that the test-runner action could not activate. Tests that need several
    /// frames ([UnityTest]) cannot run synchronously and are left out by the test framework.
    /// </summary>
    public static class EditModeCi
    {
        public static void Run()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-pkvTestResults");
            string output = index >= 0 && index + 1 < args.Length ? args[index + 1] : "editmode-results.xml";
            var callbacks = new Callbacks(output);
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(callbacks);
            api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode }) { runSynchronously = true });
            if (!callbacks.Finished)
                throw new InvalidOperationException("The EditMode run did not finish.");
            Debug.Log($"PKV EDITMODE total={callbacks.Total} passed={callbacks.Passed} failed={callbacks.Failed} skipped={callbacks.Skipped} results={output}");
            if (callbacks.Failed > 0)
                throw new InvalidOperationException(callbacks.Failed + " EditMode tests failed.");
        }

        sealed class Callbacks : ICallbacks
        {
            readonly string output;
            public bool Finished;
            public int Total, Passed, Failed, Skipped;
            public Callbacks(string output) => this.output = output;
            public void RunStarted(ITestAdaptor testsToRun) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result)
            {
                if (result.Test.IsSuite) return;
                if (result.TestStatus == TestStatus.Failed) Debug.LogError("PKV EDITMODE FAILED: " + result.Test.FullName + " " + result.Message);
            }
            public void RunFinished(ITestResultAdaptor result)
            {
                Total = result.PassCount + result.FailCount + result.SkipCount + result.InconclusiveCount;
                Passed = result.PassCount; Failed = result.FailCount; Skipped = result.SkipCount + result.InconclusiveCount;
                string folder = Path.GetDirectoryName(Path.GetFullPath(output));
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                File.WriteAllText(output, result.ToXml().OuterXml);
                Finished = true;
            }
        }
    }
}
#endif
