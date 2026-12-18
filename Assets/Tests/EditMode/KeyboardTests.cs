using Match3.Core;
using NUnit.Framework;

namespace Match3.Tests
{
    public class KeyboardLayoutTests
    {
        [Test]
        public void EveryRowIsExactlyTheSameWidth()
        {
            for (int row = 0; row < KeyboardLayout.RowCount; row++)
            {
                float width = 0f;
                foreach (KeySpec key in KeyboardLayout.GetRow(row)) width += key.Width;
                Assert.AreEqual(KeyboardLayout.RowWidth, width, 0.0001f, "row " + row);
            }
        }

        [Test]
        public void EveryKeyHasALabelAndAPositiveWidth()
        {
            for (int row = 0; row < KeyboardLayout.RowCount; row++)
            {
                foreach (KeySpec key in KeyboardLayout.GetRow(row))
                {
                    Assert.IsNotEmpty(key.Label, "row " + row);
                    Assert.Greater(key.Width, 0f, key.Label);
                }
            }
        }

        [Test]
        public void TopRowStartsWithBackquoteAndBottomRowHasTheSpaceBar()
        {
            Assert.AreEqual("`", KeyboardLayout.GetRow(0)[0].Label);

            bool hasSpace = false;
            foreach (KeySpec key in KeyboardLayout.GetRow(KeyboardLayout.RowCount - 1))
            {
                if (key.Label == "Space") { hasSpace = true; Assert.AreEqual(6.25f, key.Width, 0.0001f); }
            }
            Assert.IsTrue(hasSpace);
        }

        [Test]
        public void OutOfRangeRowsAreRejected()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => KeyboardLayout.GetRow(-1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => KeyboardLayout.GetRow(KeyboardLayout.RowCount));
        }
    }

    public class ProgressRepositoryTests
    {
        class FakeStore : IProgressStore
        {
            public string Text;
            public string Load() { return Text; }
            public void Save(string text) { Text = text; }
        }

        static ProgressionPlan MakePlan()
        {
            return new ProgressionPlan(5, new ChapterPlan(1, 1));
        }

        [Test]
        public void NothingSavedGivesFreshProgress()
        {
            var repo = new ProgressRepository(new FakeStore(), MakePlan());
            PlayerProgress p = repo.Load();
            Assert.AreEqual(0, p.Keycaps);
            Assert.AreEqual(1, p.NextLevel);
        }

        [Test]
        public void SavedProgressComesBack()
        {
            var store = new FakeStore();
            var repo = new ProgressRepository(store, MakePlan());

            PlayerProgress p = repo.Load();
            p.CompleteLevel(1);
            p.CompleteLevel(2);
            p.BuildNextTask();
            repo.Save(p);

            PlayerProgress loaded = new ProgressRepository(store, MakePlan()).Load();
            Assert.AreEqual(1, loaded.Keycaps);
            Assert.AreEqual(2, loaded.LevelsCompleted);
            Assert.AreEqual(1, loaded.TasksDone);
        }

        [Test]
        public void DamagedSaveGivesFreshProgress()
        {
            var repo = new ProgressRepository(new FakeStore { Text = "not a save" }, MakePlan());
            Assert.AreEqual(0, repo.Load().LevelsCompleted);
        }
    }

    public class ClickSynthTests
    {
        [Test]
        public void LengthMatchesSampleRateTimesSeconds()
        {
            float[] samples = ClickSynth.Generate(44100, 2000f, 0.01f, 0.5f, 0.1f, 1);
            Assert.AreEqual(4410, samples.Length);
        }

        [Test]
        public void SamplesStayWithinMinusOneAndOneAndAreNotSilent()
        {
            float[] samples = ClickSynth.Generate(44100, 2000f, 0.01f, 1.5f, 0.1f, 1); // noiseMix above 1 is clamped
            float peak = 0f;
            foreach (float s in samples)
            {
                Assert.LessOrEqual(System.Math.Abs(s), 1f);
                peak = System.Math.Max(peak, System.Math.Abs(s));
            }
            Assert.Greater(peak, 0.05f);
        }

        [Test]
        public void TheSoundFadesToSilence()
        {
            float[] samples = ClickSynth.Generate(44100, 200f, 0.01f, 0.3f, 0.2f, 1);
            Assert.Less(System.Math.Abs(samples[samples.Length - 1]), 0.001f);
        }

        [Test]
        public void SameInputsGiveTheSameSoundAndADifferentSeedChangesTheNoise()
        {
            float[] a = ClickSynth.Generate(44100, 2000f, 0.01f, 0.5f, 0.05f, 7);
            float[] b = ClickSynth.Generate(44100, 2000f, 0.01f, 0.5f, 0.05f, 7);
            float[] c = ClickSynth.Generate(44100, 2000f, 0.01f, 0.5f, 0.05f, 8);
            CollectionAssert.AreEqual(a, b);
            CollectionAssert.AreNotEqual(a, c);
        }

        [Test]
        public void BadInputsAreRejected()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => ClickSynth.Generate(0, 100f, 0.01f, 0.5f, 0.1f, 1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => ClickSynth.Generate(44100, 100f, 0f, 0.5f, 0.1f, 1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => ClickSynth.Generate(44100, 100f, 0.01f, 0.5f, 0f, 1));
        }
    }
}
