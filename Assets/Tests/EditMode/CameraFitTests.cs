using Match3.Core;
using NUnit.Framework;

namespace Match3.Tests
{
    public class CameraFitTests
    {
        const int Size = 8;
        const float Top = 2f, Bottom = 1.5f, Side = 0.5f;

        // Screen shapes (width / height) that matter: phones, a tablet, and landscape.
        static readonly float[] Aspects = { 9f / 16f, 9f / 19.5f, 3f / 4f, 4f / 3f, 16f / 9f };

        static void AssertBoardFits(CameraFit.Result r, float aspect)
        {
            float halfHeight = r.OrthoSize;
            float halfWidth = r.OrthoSize * aspect;

            // Board edges, with the margins that must stay free.
            Assert.GreaterOrEqual(r.CenterY + halfHeight, Size - 0.5f + Top - 0.0001f, "top margin");
            Assert.LessOrEqual(r.CenterY - halfHeight, -0.5f - Bottom + 0.0001f, "bottom margin");
            Assert.LessOrEqual(r.CenterX - halfWidth, -0.5f - Side + 0.0001f, "side margin (left)");
            Assert.GreaterOrEqual(r.CenterX + halfWidth, Size - 0.5f + Side - 0.0001f, "side margin (right)");
        }

        [Test]
        public void BoardAndMarginsFitOnEveryScreenShape()
        {
            foreach (float aspect in Aspects)
            {
                CameraFit.Result r = CameraFit.Compute(Size, Size, aspect, Top, Bottom, Side);
                AssertBoardFits(r, aspect);
            }
        }

        [Test]
        public void BoardIsCentredHorizontally()
        {
            Assert.AreEqual(3.5f, CameraFit.Compute(Size, Size, 0.5f, Top, Bottom, Side).CenterX, 0.0001f);
        }

        [Test]
        public void TallPhoneIsLimitedByWidth()
        {
            // 9:16 -> width needs (8 + 1) / (2 * 0.5625) = 8 units of half-height, more than the height needs (5.75).
            CameraFit.Result r = CameraFit.Compute(Size, Size, 9f / 16f, Top, Bottom, Side);
            Assert.AreEqual(8f, r.OrthoSize, 0.0001f);
        }

        [Test]
        public void LandscapeIsLimitedByHeight()
        {
            CameraFit.Result r = CameraFit.Compute(Size, Size, 16f / 9f, Top, Bottom, Side);
            Assert.AreEqual((Size + Top + Bottom) / 2f, r.OrthoSize, 0.0001f);
        }

        [Test]
        public void SpareHeightIsSharedSoTheBoardStaysCentredBetweenTheMargins()
        {
            // Tall phone: 16 visible units - 11.5 needed = 4.5 spare, so 2.25 extra above and 2.25 extra below.
            float aspect = 9f / 16f;
            CameraFit.Result r = CameraFit.Compute(Size, Size, aspect, Top, Bottom, Side);
            float spaceBelow = (-0.5f) - (r.CenterY - r.OrthoSize);
            float spaceAbove = (r.CenterY + r.OrthoSize) - (Size - 0.5f);
            Assert.AreEqual(Bottom + 2.25f, spaceBelow, 0.0001f);
            Assert.AreEqual(Top + 2.25f, spaceAbove, 0.0001f);
        }
    }
}
