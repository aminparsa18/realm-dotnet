////////////////////////////////////////////////////////////////////////////
//
// Copyright 2022 Realm Inc.
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
// http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
//
////////////////////////////////////////////////////////////////////////////

using Android.App;
using Android.Content;
using Android.OS;
using Android.Runtime;

namespace Tests.Maui.Platforms.Android
{
    [Instrumentation(Name = "io.realm.mauitests.TestRunner")]
    public class TestRunnerInstrumentation : Instrumentation
    {
        // Further xUnit arguments come from `adb shell am instrument -e args '...'`, e.g. "-class Realms.Tests.Database.AccessTests".
        private List<string> _args = new() { "--headless" };

        public TestRunnerInstrumentation(IntPtr javaReference, JniHandleOwnership transfer) : base(javaReference, transfer)
        {
        }

        /// <summary>
        /// Gets the instrumentation driving a headless run (<c>adb shell am instrument</c>), or <c>null</c> otherwise.
        /// </summary>
        public static TestRunnerInstrumentation? Current { get; private set; }

        /// <summary>
        /// Reports the run's result to <c>am instrument</c> and ends the instrumentation. The system then stops
        /// the process, which avoids the native crash (RenderThread SIGSEGV) that <c>Environment.Exit</c> caused.
        /// </summary>
        /// <param name="exitCode">The test runner's exit code (0 when all tests passed).</param>
        /// <param name="summary">Text shown by <c>am instrument</c> as the result stream.</param>
        public void FinishRun(int exitCode, string summary)
        {
            var results = new Bundle();
            results.PutInt("exitCode", exitCode);
            results.PutString(ReportKeyStreamresult, $"{summary.TrimEnd()}\nexit code: {exitCode}\n");

            Finish(exitCode == 0 ? Result.Ok : Result.Canceled, results);
        }

        public override void OnCreate(Bundle? arguments)
        {
            base.OnCreate(arguments);
            Current = this;

            var args = arguments?.GetString("args");
            if (args != null)
            {
                _args.AddRange(Realms.Tests.TestHelpers.SplitArguments(args));
            }

            Start();
        }

        public override void CallApplicationOnCreate(global::Android.App.Application? app)
        {
            ((MainApplication)app!).Args = _args.ToArray();
            base.CallApplicationOnCreate(app);
        }

        public override void OnStart()
        {
            var intent = new Intent(Context!, typeof(MainActivity));
            intent.SetFlags(ActivityFlags.NewTask);
            StartActivitySync(intent);
        }
    }
}

