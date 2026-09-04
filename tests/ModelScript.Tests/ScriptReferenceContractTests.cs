using Microsoft.VisualStudio.TestTools.UnitTesting;
using ModelScript.Application.Services;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Commands.Curves;
using ModelScript.Scripting.Commands.Profiles;
using ModelScript.Scripting.Commands.Solids;
using ModelScript.Scripting.Models;
using System.Collections.Generic;
using System.Linq;

namespace ModelScript.Tests
{
    [TestClass]
    public sealed class ScriptReferenceContractTests
    {
        [TestMethod]
        public void SweepPathAcceptsCurvesButRejectsPointsAndProfiles()
        {
            SweepSolidCommand sweep = new();

            Assert.IsTrue(ScriptCommandReferenceService.IsCompatible(sweep, nameof(SweepSolidCommand.PathId), new LineStringCommand()));
            Assert.IsTrue(ScriptCommandReferenceService.IsCompatible(sweep, nameof(SweepSolidCommand.PathId), new ArcLineCommand()));
            Assert.IsTrue(ScriptCommandReferenceService.IsCompatible(sweep, nameof(SweepSolidCommand.PathId), new SplineLineCommand()));
            Assert.IsTrue(ScriptCommandReferenceService.IsCompatible(sweep, nameof(SweepSolidCommand.PathId), new HelixCurveCommand()));

            Assert.IsFalse(ScriptCommandReferenceService.IsCompatible(sweep, nameof(SweepSolidCommand.PathId), new PointCommand()));
            Assert.IsFalse(ScriptCommandReferenceService.IsCompatible(sweep, nameof(SweepSolidCommand.PathId), new CircleShapeCommand()));
        }

        [TestMethod]
        public void ProfileReferencesRejectPoints()
        {
            ExtrudeSolidCommand extrude = new();
            RevolutionSolidCommand revolve = new();
            LoftSolidCommand loft = new();

            Assert.IsFalse(ScriptCommandReferenceService.IsCompatible(extrude, nameof(ExtrudeSolidCommand.ProfileId), new PointCommand()));
            Assert.IsFalse(ScriptCommandReferenceService.IsCompatible(revolve, nameof(RevolutionSolidCommand.ProfileId), new PointCommand()));
            Assert.IsFalse(ScriptCommandReferenceService.IsCompatible(loft, nameof(LoftSolidCommand.SectionIds), new PointCommand()));

            Assert.IsTrue(ScriptCommandReferenceService.IsCompatible(extrude, nameof(ExtrudeSolidCommand.ProfileId), new SplineLineCommand()));
            Assert.IsTrue(ScriptCommandReferenceService.IsCompatible(revolve, nameof(RevolutionSolidCommand.ProfileId), new CircleShapeCommand()));
        }

        [TestMethod]
        public void OffsetTargetAcceptsOnlySolids()
        {
            OffsetSolidCommand offset = new();

            Assert.IsTrue(ScriptCommandReferenceService.IsCompatible(offset, nameof(OffsetSolidCommand.TargetId), new BoxSolidCommand()));
            Assert.IsFalse(ScriptCommandReferenceService.IsCompatible(offset, nameof(OffsetSolidCommand.TargetId), new CircleShapeCommand()));
            Assert.IsFalse(ScriptCommandReferenceService.IsCompatible(offset, nameof(OffsetSolidCommand.TargetId), new PointCommand()));
        }

        [TestMethod]
        public void ReferenceInspectorKeepsDistinctOwnersWithSameDisplayName()
        {
            RectangleShapeCommand profile = new()
            {
                Id = "11111111111111111111111111111111",
                Name = "Profile"
            };
            ExtrudeSolidCommand first = new()
            {
                Id = "22222222222222222222222222222222",
                Name = "Extrude",
                ProfileId = profile.Id
            };
            ExtrudeSolidCommand second = new()
            {
                Id = "33333333333333333333333333333333",
                Name = "Extrude",
                ProfileId = profile.Id
            };

            ScriptInfo script = new()
            {
                Id = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
                Name = "References"
            };
            script.InputCommands.Add(profile);
            script.InputCommands.Add(first);
            script.InputCommands.Add(second);

            var usages = ScriptReferenceInspector.FindCommandReferences(script, profile.Id);

            Assert.AreEqual(2, usages.Count);
            Assert.IsTrue(usages.Any(x => ReferenceEquals(x.Owner, first) && x.PropertyName == nameof(ExtrudeSolidCommand.ProfileId)));
            Assert.IsTrue(usages.Any(x => ReferenceEquals(x.Owner, second) && x.PropertyName == nameof(ExtrudeSolidCommand.ProfileId)));
        }

        [TestMethod]
        public void ValueReferenceUsagesExposeExactOwnerAndProperty()
        {
            ScriptParameterInfo parameter = new()
            {
                Name = "Width"
            };
            BoxSolidCommand box = new()
            {
                Id = "11111111111111111111111111111111",
                Name = "Box",
                OriginX = "0",
                OriginY = "0",
                OriginZ = "0",
                Length = "Width",
                Width = "10",
                Height = "10"
            };

            ScriptInfo script = new()
            {
                Id = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
                Name = "References"
            };
            script.ScriptParameterInfos.Add(parameter);
            script.InputCommands.Add(box);

            var usages = ScriptReferenceInspector.FindValueReferences(script, parameter.Name);

            Assert.AreEqual(1, usages.Count);
            Assert.IsTrue(ReferenceEquals(usages[0].Owner, box));
            Assert.AreEqual(nameof(BoxSolidCommand.Length), usages[0].PropertyName);
        }

        [TestMethod]
        public void CommandReferenceServiceUsesPersistenceReferenceContract()
        {
            BoxSolidCommand source = new()
            {
                Id = "11111111111111111111111111111111",
                Name = "Source"
            };
            OffsetSolidCommand offset = new()
            {
                Id = "22222222222222222222222222222222",
                Name = "Offset",
                TargetId = source.Id
            };

            IReadOnlyList<string> ids = ScriptCommandReferenceService.GetReferencedCommandIds(offset);

            CollectionAssert.AreEqual(new[] { source.Id }, ids.ToArray());
        }

        [TestMethod]
        public void CommandReferenceServiceResolvesCurrentTargetByStableId()
        {
            RectangleShapeCommand profile = new()
            {
                Id = "11111111111111111111111111111111",
                Name = "Profile"
            };
            ExtrudeSolidCommand extrude = new()
            {
                Id = "22222222222222222222222222222222",
                Name = "Extrude",
                ProfileId = profile.Id
            };
            var commands = new BaseCommand[] { profile, extrude }.ToList();
            profile.InputCommands = commands;
            extrude.InputCommands = commands;

            BaseCommand resolved = ScriptCommandReferenceService.FindReferencedCommand(extrude, extrude.ProfileId);

            Assert.IsTrue(ReferenceEquals(profile, resolved));
            Assert.IsNull(ScriptCommandReferenceService.FindReferencedCommand(extrude, "ffffffffffffffffffffffffffffffff"));
        }

        [TestMethod]
        public void OffsetReferenceCycleIsRejected()
        {
            OffsetSolidCommand first = new()
            {
                Id = "11111111111111111111111111111111",
                Name = "First",
                Offset = "1",
                Tolerance = "0.001"
            };
            OffsetSolidCommand second = new()
            {
                Id = "22222222222222222222222222222222",
                Name = "Second",
                Offset = "1",
                Tolerance = "0.001"
            };
            first.TargetId = second.Id;
            second.TargetId = first.Id;

            ScriptInfo script = new()
            {
                Id = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
                Name = "Cycle"
            };
            script.InputCommands.Add(first);
            script.InputCommands.Add(second);

            var result = new ScriptValidator().ValidateForSave(script);

            Assert.IsFalse(result.Success);
            Assert.IsTrue(result.Errors.Any(x =>
                x == "Validation_CommandCycle" ||
                (x.Contains("First") && x.Contains("Second"))));
        }
    }
}
