using UnityEngine;
using UnityEngine.Rendering;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private Color32[] RenderAntPoses(int frameSize)
        {
            Material material = Resources.Load<Material>(InterfaceArtPath + "Toony/AntShell");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || material == null || !material.shader.isSupported)
                return null;

            int columns = GaitFrameCount + 1, rows = MatchColors.Length;
            int width = columns * frameSize, height = rows * frameSize;
            var geometry = new AntGeometry();
            for (int row = 0; row < rows; row++)
                for (int column = 0; column < columns; column++)
                    geometry.AddAnt(new Vector3(column, rows - row - 1), MatchColors[row],
                        column == 0 ? 0 : (column - 1) * 2 * Mathf.PI / GaitFrameCount, column != 0);

            return RenderToonMesh(geometry.BuildMesh("Ant pose geometry"), material, width, height,
                Matrix4x4.Ortho(0, columns, 0, rows, .1f, 8f));
        }

        private sealed class AntGeometry : ToonGeometry
        {
            private static readonly Color Eyes = new(.075f, .063f, .048f, .4f);

            internal void AddAnt(Vector3 offset, Color shell, float cycle, bool walking)
            {
                Color legs = new(shell.r * .65f, shell.g * .65f, shell.b * .65f, .32f);
                Color joints = new(shell.r * .82f, shell.g * .82f, shell.b * .82f, .45f);
                var thorax = offset + new Vector3(.50f, .55f, .08f);
                var head = offset + new Vector3(.50f, .725f, .085f);
                var abdomen = offset + new Vector3(.50f, .286f, .106f);
                AddEllipsoid(abdomen, new Vector3(.137f, .164f, .123f), Quaternion.identity, shell, 16, 10);
                AddEllipsoid(offset + new Vector3(.50f, .432f, .08f), new Vector3(.058f, .057f, .052f),
                    Quaternion.identity, joints, 10, 6);
                AddEllipsoid(thorax, new Vector3(.081f, .109f, .073f), Quaternion.identity, shell, 14, 9);
                AddEllipsoid(head, new Vector3(.115f, .10f, .094f), Quaternion.identity, shell, 16, 10);

                for (int side = -1; side <= 1; side += 2)
                {
                    AddEllipsoid(head + new Vector3(side * .086f, .031f, .061f),
                        new Vector3(.032f, .042f, .025f), Quaternion.Euler(0, side * 26, -side * 18), Eyes, 12, 7);
                    Vector3 feeler = head + new Vector3(side * .063f, .067f, .021f);
                    Vector3 elbow = offset + new Vector3(.50f + side * .135f, .869f, .102f);
                    Vector3 tip = offset + new Vector3(.50f + side * .207f, .934f, .072f);
                    AddSegment(feeler, elbow, .014f, joints);
                    AddSegment(elbow, tip, .0115f, legs);
                    AddEllipsoid(elbow, Vector3.one * .012f, Quaternion.identity, joints, 8, 5);

                    for (int leg = 0; leg < 3; leg++)
                        AddLeg(offset, side, leg, cycle, walking, joints, legs);
                }
            }

            private void AddLeg(Vector3 offset, int side, int leg, float cycle, bool walking, Color joint, Color lowerLeg)
            {
                int rank = 1 - leg;
                // Opposing tripods swing out of phase as the three feet of the other tripod are planted.
                float phase = cycle + (side > 0 ? Mathf.PI : 0) + leg * Mathf.PI;
                float stride = walking ? .066f * Mathf.Cos(phase) : 0;
                float lift = walking ? Mathf.Max(0, Mathf.Sin(phase)) * .046f : 0;
                Vector3 hip = offset + new Vector3(.50f + side * .052f, .55f + rank * .073f, .058f);
                Vector3 knee = offset + new Vector3(.50f + side * (.176f + .4f * lift),
                    .55f + rank * .136f + .42f * stride, .095f + .65f * lift);
                float stance = leg == 1 ? .302f : .26f;
                Vector3 foot = offset + new Vector3(.50f + side * (stance - lift),
                    .535f + rank * .228f + stride, .018f + lift);
                AddSegment(hip, knee, .022f, joint);
                AddEllipsoid(knee, Vector3.one * .019f, Quaternion.identity, joint, 8, 5);
                AddSegment(knee, foot, .014f, lowerLeg);
                AddSegment(foot, foot + new Vector3(side * .024f, -.024f, -.008f), .009f, lowerLeg);
            }

            private void AddSegment(Vector3 start, Vector3 end, float radius, Color color)
            {
                Vector3 direction = end - start;
                AddEllipsoid((start + end) * .5f, new Vector3(radius, direction.magnitude * .5f + radius * .45f, radius),
                    Quaternion.FromToRotation(Vector3.up, direction), color, 8, 5);
            }
        }
    }
}
