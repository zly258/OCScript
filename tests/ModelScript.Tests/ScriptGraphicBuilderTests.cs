using Microsoft.VisualStudio.TestTools.UnitTesting;
using ModelScript.Graphics;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Commands.Curves;
using ModelScript.Scripting.Commands.Profiles;
using ModelScript.Scripting.Commands.Solids;
using ModelScript.Scripting.Common;
using ModelScript.Scripting.Transforms;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ModelScript.Tests
{
    [TestClass]
    public sealed class ScriptGraphicBuilderTests
    {
        private static readonly string[] ExpectedBoxMoveCalls = { "CreateBox", "Translate" };
        private static readonly string[] ExpectedExtrudeCalls = { "CreatePolyline", "Extrude" };

        [TestMethod]
        public void BoxWithMoveCreatesPrimitiveThenTransformsIt()
        {
            BoxSolidCommand command = CreateBox();
            command.Transforms.Add(new MoveCommand
            {
                Name = "Move",
                VecX = "5",
                VecY = "6",
                VecZ = "7"
            });

            FakeGraphicRuntime runtime = new();
            IReadOnlyList<IGraphicEntity> result = new ScriptGraphicBuilder().CreateGraphics(command, runtime);

            Assert.AreEqual(1, result.Count);
            CollectionAssert.AreEqual(ExpectedBoxMoveCalls, runtime.Calls.ToArray());
        }

        [TestMethod]
        public void BoxWithScaleUsesRuntimeScale()
        {
            BoxSolidCommand command = CreateBox();
            command.Transforms.Add(new ScaleCommand
            {
                Name = "Scale",
                CenterX = "0",
                CenterY = "0",
                CenterZ = "0",
                FactorX = "2",
                FactorY = "1.5",
                FactorZ = "0.5"
            });

            FakeGraphicRuntime runtime = new();
            IReadOnlyList<IGraphicEntity> result = new ScriptGraphicBuilder().CreateGraphics(command, runtime);

            Assert.AreEqual(1, result.Count);
            CollectionAssert.AreEqual(new[] { "CreateBox", "Scale" }, runtime.Calls.ToArray());
        }

        [TestMethod]
        public void LinearArrayReturnsOriginalAndTranslatedCopies()
        {
            BoxSolidCommand command = CreateBox();
            command.Transforms.Add(new LineArrayCommand
            {
                Name = "Array",
                VecX = "10",
                VecY = "0",
                VecZ = "0",
                ArrayNumber = "3"
            });

            FakeGraphicRuntime runtime = new();
            IReadOnlyList<IGraphicEntity> result = new ScriptGraphicBuilder().CreateGraphics(command, runtime);

            Assert.AreEqual(3, result.Count);
            Assert.AreEqual(1, runtime.Calls.Count(x => x == "CreateBox"));
            Assert.AreEqual(2, runtime.Calls.Count(x => x == "Translate"));
        }

        [TestMethod]
        public void SplineUsesRuntimeSpline()
        {
            SplineLineCommand spline = new()
            {
                Name = "Spline",
                Points = new List<Point2String>
                {
                    new() { X = "0", Y = "0" },
                    new() { X = "10", Y = "5" },
                    new() { X = "20", Y = "0" }
                },
                Periodic = false
            };

            FakeGraphicRuntime runtime = new();
            IReadOnlyList<IGraphicEntity> result = new ScriptGraphicBuilder().CreateGraphics(spline, runtime);

            Assert.AreEqual(1, result.Count);
            CollectionAssert.AreEqual(new[] { "CreateSpline" }, runtime.Calls.ToArray());
        }

        [TestMethod]
        public void ExtrudeResolvesProfileByStableCommandId()
        {
            RectangleShapeCommand profile = new()
            {
                Id = "11111111111111111111111111111111",
                Name = "Profile",
                OriginX = "0",
                OriginY = "0",
                Length = "20",
                Width = "10"
            };
            ExtrudeSolidCommand extrude = new()
            {
                Id = "22222222222222222222222222222222",
                Name = "Extrude",
                ProfileId = profile.Id,
                VecX = "0",
                VecY = "0",
                VecZ = "30",
                IsSmartSolid = true
            };
            List<BaseCommand> commands = new() { profile, extrude };
            profile.InputCommands = commands;
            extrude.InputCommands = commands;

            FakeGraphicRuntime runtime = new();
            IReadOnlyList<IGraphicEntity> result = new ScriptGraphicBuilder().CreateGraphics(extrude, runtime);

            Assert.AreEqual(1, result.Count);
            CollectionAssert.AreEqual(ExpectedExtrudeCalls, runtime.Calls.ToArray());
        }

        [TestMethod]
        public void AllCommandsShowcaseBuildsSuccessfully()
        {
            string repoRoot = FindRepositoryRoot();
            string path = System.IO.Path.Combine(repoRoot, "Samples", "zh-CN", "all-commands.json");
            Assert.IsTrue(System.IO.File.Exists(path), "all-commands.json sample not found.");

            string json = System.IO.File.ReadAllText(path);
            var script = ModelScript.Scripting.Serialization.ScriptJsonSerializer.Deserialize(json);
            ModelScript.Application.Services.ScriptModelContextService.Normalize(script);

            FakeGraphicRuntime runtime = new();
            ScriptGraphicBuilder builder = new();
            foreach (BaseCommand command in script.InputCommands)
            {
                IReadOnlyList<IGraphicEntity> entities = builder.CreateGraphics(command, runtime);
                Assert.IsNotNull(entities, $"Command {command.Name} ({command.GetType().Name}) returned null entities.");
            }
        }

        private static string FindRepositoryRoot()
        {
            System.IO.DirectoryInfo directory = new(AppContext.BaseDirectory);
            while (directory is not null)
            {
                if (System.IO.File.Exists(System.IO.Path.Combine(directory.FullName, "ModelScript.sln")))
                    return directory.FullName;
                directory = directory.Parent;
            }
            throw new System.IO.DirectoryNotFoundException("ModelScript repository root was not found.");
        }

        private static BoxSolidCommand CreateBox()
        {
            return new BoxSolidCommand
            {
                Id = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
                Name = "Box",
                OriginX = "0",
                OriginY = "0",
                OriginZ = "0",
                Length = "10",
                Width = "20",
                Height = "30"
            };
        }

        private sealed class FakeGraphicEntity : IGraphicEntity
        {
            public FakeGraphicEntity(int id) => Id = id;
            public int Id { get; }
        }

        private sealed class FakeGraphicRuntime : IGraphicRuntime
        {
            private int _nextId;

            public List<string> Calls { get; } = new();

            public IGraphicEntity CreatePoint(GraphicPoint3D point) => New("CreatePoint");
            public IGraphicEntity CreateLine(GraphicPoint3D start, GraphicPoint3D endPoint) => New("CreateLine");
            public IGraphicEntity CreatePolyline(IReadOnlyList<GraphicPoint3D> points, bool closed) => New("CreatePolyline");
            public IGraphicEntity CreateSpline(IReadOnlyList<GraphicPoint3D> points, bool periodic) => New("CreateSpline");
            public IGraphicEntity CreateEllipse(GraphicPoint3D center, double radiusX, double radiusY, double startAngleDeg, double sweepAngleDeg, bool closed) => New("CreateEllipse");
            public IGraphicEntity CreateBox(double length, double width, double height) => New("CreateBox");
            public IGraphicEntity CreateCone(double bottomRadius, double topRadius, double height) => New("CreateCone");
            public IGraphicEntity CreateCylinder(double outerRadius, double innerRadius, double height, double sweepAngleDeg) => New("CreateCylinder");
            public IGraphicEntity CreateSphere(double radius) => New("CreateSphere");
            public IGraphicEntity CreateEllipsoid(double radiusX, double radiusY, double radiusZ) => New("CreateEllipsoid");
            public IGraphicEntity CreateTorus(double majorRadius, double minorRadius, double sweepAngleDeg) => New("CreateTorus");
            public IGraphicEntity CreateWedge(double dx, double dy, double dz, double ltx) => New("CreateWedge");
            public IGraphicEntity CreateHelix(double radius, double pitch, double turns) => New("CreateHelix");
            public IGraphicEntity OffsetSolid(IGraphicEntity solid, double offset, double tolerance) => Transform("OffsetSolid", solid);
            public IGraphicEntity Extrude(IGraphicEntity profile, GraphicVector3D direction, bool isSmartSolid) => Transform("Extrude", profile);
            public IGraphicEntity Revolve(IGraphicEntity profile, GraphicVector3D axis, double sweepAngleDeg, bool isSmartSolid) => Transform("Revolve", profile);
            public IGraphicEntity Sweep(IGraphicEntity profile, IGraphicEntity path, bool isSmartSolid) => Transform("Sweep", profile);
            public IGraphicEntity Loft(IReadOnlyList<IGraphicEntity> sections, bool isSolid) => New("Loft");
            public IGraphicEntity ApplyBoolean(IGraphicEntity primarySolid, IGraphicEntity secondarySolid, string operationName) => Transform("Boolean", primarySolid);
            public IGraphicEntity FilletEdges(IGraphicEntity entity, IReadOnlyList<EdgeTopologyReference> edgeReferences, double radius, bool allEdges) => Transform("FilletEdges", entity);
            public IGraphicEntity ChamferEdges(IGraphicEntity entity, IReadOnlyList<EdgeTopologyReference> edgeReferences, double distance, bool allEdges) => Transform("ChamferEdges", entity);
            public IGraphicEntity CreateCurveSet(IReadOnlyList<IGraphicEntity> curves) => New("CreateCurveSet");
            public IGraphicEntity Translate(IGraphicEntity entity, GraphicVector3D offset) => Transform("Translate", entity);
            public IGraphicEntity Rotate(IGraphicEntity entity, GraphicPoint3D axisPoint, GraphicVector3D axisDirection, double angleDeg) => Transform("Rotate", entity);
            public IGraphicEntity Scale(IGraphicEntity entity, GraphicPoint3D center, double factorX, double factorY, double factorZ) => Transform("Scale", entity);
            public IGraphicEntity MirrorPlane(IGraphicEntity entity, GraphicPoint3D planePoint, GraphicVector3D planeNormal) => Transform("MirrorPlane", entity);

            private FakeGraphicEntity New(string call)
            {
                Calls.Add(call);
                return new FakeGraphicEntity(++_nextId);
            }

            private FakeGraphicEntity Transform(string call, IGraphicEntity source)
            {
                Assert.IsNotNull(source);
                return New(call);
            }
        }
    }
}
