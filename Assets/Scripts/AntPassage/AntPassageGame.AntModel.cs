using UnityEngine;
using UnityEngine.Rendering;
using static SaucerAnts.AntPassagePuzzle;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private const int AntHeadingCount = 5, AntPoseSize = 64, LegacyAntPoseSize = 96;
        private const int PosesPerHeading = GaitFrameCount + 1;
        private static readonly Vector3 AntPosePivot = new(.5f, .5f, .13f);
        private Texture2D antPoseAtlas;
        private int antPoseSize;
        private bool directionalAntPoses;

        private Color32[] RenderAntPoses(int frameSize)
        {
            Material material = Resources.Load<Material>(InterfaceArtPath + "Toony/AntShell");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || material == null || !material.shader.isSupported)
                return null;

            int columns = PosesPerHeading * AntHeadingCount, rows = MatchColors.Length;
            int width = columns * frameSize, height = rows * frameSize;
            var geometry = new AntGeometry();
            for (int column = 0; column < columns; column++)
            {
                int frame = column % PosesPerHeading;
                geometry.AddAnt(new Vector3(column, 0),
                    frame == 0 ? 0 : (frame - 1) * 2 * Mathf.PI / GaitFrameCount, frame != 0,
                    column / PosesPerHeading * 45);
            }

            return ToonMeshRenderer.Render(geometry.BuildMesh("Ant pose geometry"), material, width, height,
                Matrix4x4.Ortho(0, columns, 0, rows, .1f, 8f), Application.IsPlaying(gameObject), MatchColors);
        }

        private Rect AntPoseUv(char ink, float gait, float heading, out float rotation)
        {
            int direction = directionalAntPoses ? Mathf.RoundToInt(Mathf.DeltaAngle(0, heading) / 45) : 0;
            rotation = Mathf.DeltaAngle(direction * 45, heading);
            int frame = gait < 0 ? 0 : 1 + (int)(Mathf.Repeat(gait, 1) * GaitFrameCount);
            int left = (Mathf.Abs(direction) * PosesPerHeading + frame) * antPoseSize;
            int bottom = (DisplayAntColors.Length - 1 - DisplayAntColors.IndexOf(ink)) * antPoseSize;
            float width = (antPoseSize - 1f) / antPoseAtlas.width;
            float u = (left + .5f) / antPoseAtlas.width;
            return new Rect(direction < 0 ? u + width : u, (bottom + .5f) / antPoseAtlas.height,
                direction < 0 ? -width : width, (antPoseSize - 1f) / antPoseAtlas.height);
        }

        private sealed class AntGeometry : ToonGeometry
        {
            private static readonly Color EyeWhite = new(.96f, .98f, 1f, .10f);
            private static readonly Color Pupil = new(.025f, .035f, .051f, .15f);
            private static readonly Color EyeGlint = new(1, .99f, .93f, 0);
            private Quaternion pose;
            private Vector3 origin;

            internal void AddAnt(Vector3 offset, float cycle, bool walking, int heading)
            {
                origin = offset;
                pose = Quaternion.Euler(-31, 0, 0) * Quaternion.Euler(0, 0, -heading);
                Color body = TintedSurface(1, .27f);
                Color legs = TintedSurface(.79f, .20f);
                Color joints = TintedSurface(.91f, .23f);
                float bob = walking ? .012f * Mathf.Sin(cycle * 2) : 0;
                float sway = walking ? .012f * Mathf.Sin(cycle) : 0;
                var thorax = new Vector3(.50f, .504f, .141f + bob);
                var head = new Vector3(.50f + sway, .711f, .209f + bob);
                var abdomen = new Vector3(.50f - sway * .7f, .286f, .172f + bob);
                AddPart(abdomen, new Vector3(.167f, .171f, .159f), Quaternion.identity, body, 16, 10);
                AddPart(thorax, new Vector3(.091f, .130f, .087f), Quaternion.identity, joints, 12, 8);
                AddPart(head, new Vector3(.165f, .151f, .148f), Quaternion.identity, body, 16, 10);

                for (int side = -1; side <= 1; side += 2)
                {
                    Quaternion eyeTilt = Quaternion.Euler(0, side * 34, -side * 12);
                    Vector3 eye = head + new Vector3(side * .135f, .065f, .087f);
                    AddPart(eye, new Vector3(.063f, .066f, .044f), eyeTilt, EyeWhite, 12, 8);
                    Vector3 pupil = eye + eyeTilt * new Vector3(0, .006f, .039f);
                    AddPart(pupil, new Vector3(.047f, .050f, .022f), eyeTilt, Pupil, 10, 7);
                    AddPart(pupil + eyeTilt * new Vector3(-.012f, .015f, .021f), Vector3.one * .009f,
                        Quaternion.identity, EyeGlint, 6, 3);

                    Vector3 feeler = head + new Vector3(side * .068f, .108f, .024f);
                    Vector3 elbow = head + new Vector3(side * .112f, .153f, .051f);
                    Vector3 tip = head + new Vector3(side * (.161f + sway), .186f, .062f - 1.1f * bob);
                    AddSegment(feeler, elbow, .016f, joints);
                    AddSegment(elbow, tip, .014f, joints);
                    AddPart(tip, Vector3.one * .022f, Quaternion.identity, body, 7, 5);

                    for (int leg = 0; leg < 3; leg++)
                        AddLeg(side, leg, cycle, walking, joints, legs);
                }
            }

            private void AddLeg(int side, int leg, float cycle, bool walking, Color joint, Color lowerLeg)
            {
                int rank = 1 - leg;
                // Opposing tripods swing out of phase as the three feet of the other tripod are planted.
                float phase = cycle + (side > 0 ? Mathf.PI : 0) + leg * Mathf.PI;
                float stride = walking ? .075f * Mathf.Cos(phase) : 0;
                float lift = walking ? Mathf.Max(0, Mathf.Sin(phase)) * .060f : 0;
                Vector3 hip = new(.50f + side * .063f, .51f + rank * .069f, .134f);
                Vector3 knee = new(.50f + side * (.154f + .38f * lift),
                    .51f + rank * .101f + .43f * stride, .091f + .72f * lift);
                float stance = leg == 1 ? .234f : .207f;
                Vector3 foot = new(.50f + side * (stance - lift * .45f),
                    .483f + rank * .145f + stride, .024f + lift);
                AddSegment(hip, knee, .029f, joint);
                AddPart(knee, Vector3.one * .026f, Quaternion.identity, joint, 7, 4);
                AddSegment(knee, foot, .023f, lowerLeg);
            }

            // Alpha carries gloss; values over two identify the parts that use the selected shell color.
            private static Color TintedSurface(float shade, float gloss) => new(shade, shade, shade, 2 + gloss);

            private void AddPart(Vector3 point, Vector3 radius, Quaternion rotation, Color color, int sides, int rings)
            {
                AddEllipsoid(origin + AntPosePivot + pose * (point - AntPosePivot), radius,
                    pose * rotation, color, sides, rings);
            }

            private void AddSegment(Vector3 start, Vector3 end, float radius, Color color)
            {
                Vector3 direction = end - start;
                AddPart((start + end) * .5f, new Vector3(radius, direction.magnitude * .5f + radius * .45f, radius),
                    Quaternion.FromToRotation(Vector3.up, direction), color, 7, 4);
            }
        }
    }
}
