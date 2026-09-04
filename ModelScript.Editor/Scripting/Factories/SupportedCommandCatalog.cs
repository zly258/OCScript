using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Commands.Curves;
using ModelScript.Scripting.Commands.Groups;
using ModelScript.Scripting.Commands.Profiles;
using ModelScript.Scripting.Commands.Solids;
using ModelScript.Scripting.Transforms;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ModelScript.Scripting.Factories
{
    /// <summary>
    /// Single public scripting registry. Persisted type ids, factories, categories and display keys
    /// are explicit here; Ribbon, JSON, help and validation must consume this catalog.
    /// </summary>
    public static class SupportedCommandCatalog
    {
        public static IReadOnlyList<ScriptTypeRegistration<BaseCommand>> CommandRegistrations { get; } =
            new ScriptTypeRegistration<BaseCommand>[]
            {
                RegisterCommand<PointCommand>("point", CommandCategory.Curve, "Description_PointCommand"),
                RegisterCommand<LineStringCommand>("line-string", CommandCategory.Curve, "Description_LineStringCommand"),
                RegisterCommand<SplineLineCommand>("spline-line", CommandCategory.Curve, "Description_SplineLineCommand"),
                RegisterCommand<ArcLineCommand>("arc-line", CommandCategory.Curve, "Description_ArcLineCommand"),
                RegisterCommand<EllipseArcLineCommand>("ellipse-arc-line", CommandCategory.Curve, "Description_EllipseArcLineCommand"),
                RegisterCommand<HelixCurveCommand>("helix-curve", CommandCategory.Curve, "Description_HelixCurveCommand"),
                RegisterCommand<RectangleShapeCommand>("rectangle-shape", CommandCategory.Profile, "Description_RectangleShapeCommand"),
                RegisterCommand<CircleShapeCommand>("circle-shape", CommandCategory.Profile, "Description_CircleShapeCommand"),
                RegisterCommand<EllipseShapeCommand>("ellipse-shape", CommandCategory.Profile, "Description_EllipseShapeCommand"),
                RegisterCommand<RegularPolygonShapeCommand>("regular-polygon-shape", CommandCategory.Profile, "Description_RegularPolygonShapeCommand"),
                RegisterCommand<ComboShapeCommand>("combo-shape", CommandCategory.Profile, "Description_ComboShapeCommand"),
                RegisterCommand<BoxSolidCommand>("box-solid", CommandCategory.Solid, "Description_BoxSolidCommand"),
                RegisterCommand<CylinderSolidCommand>("cylinder-solid", CommandCategory.Solid, "Description_CylinderSolidCommand"),
                RegisterCommand<TubeSolidCommand>("tube-solid", CommandCategory.Solid, "Description_TubeSolidCommand"),
                RegisterCommand<ConeSolidCommand>("cone-solid", CommandCategory.Solid, "Description_ConeSolidCommand"),
                RegisterCommand<SphereSolidCommand>("sphere-solid", CommandCategory.Solid, "Description_SphereSolidCommand"),
                RegisterCommand<EllipsoidSolidCommand>("ellipsoid-solid", CommandCategory.Solid, "Description_EllipsoidSolidCommand"),
                RegisterCommand<TorusSolidCommand>("torus-solid", CommandCategory.Solid, "Description_TorusSolidCommand"),
                RegisterCommand<WedgeSolidCommand>("wedge-solid", CommandCategory.Solid, "Description_WedgeSolidCommand"),
                RegisterCommand<OffsetSolidCommand>("offset-solid", CommandCategory.Solid, "Description_OffsetSolidCommand"),
                RegisterCommand<ExtrudeSolidCommand>("extrude-solid", CommandCategory.Solid, "Description_ExtrudeSolidCommand"),
                RegisterCommand<RevolutionSolidCommand>("revolution-solid", CommandCategory.Solid, "Description_RevolutionSolidCommand"),
                RegisterCommand<SweepSolidCommand>("sweep-solid", CommandCategory.Solid, "Description_SweepSolidCommand"),
                RegisterCommand<LoftSolidCommand>("loft-solid", CommandCategory.Solid, "Description_LoftSolidCommand"),
                RegisterCommand<BooleanSolidCommand>("boolean-solid", CommandCategory.Solid, "Description_BooleanSolidCommand"),
                RegisterCommand<GroupCommand>("group", CommandCategory.Group, "Description_GroupCommand")
            };

        public static IReadOnlyList<ScriptTypeRegistration<BaseTransformCommand>> TransformRegistrations { get; } =
            new ScriptTypeRegistration<BaseTransformCommand>[]
            {
                RegisterTransform<MoveCommand>("move", "Description_Move"),
                RegisterTransform<RotateCommand>("rotate", "Description_Rotate"),
                RegisterTransform<ScaleCommand>("scale", "Description_Scale"),
                RegisterTransform<MirrorCommand>("mirror", "Description_Mirror"),
                RegisterTransform<LineArrayCommand>("line-array", "Description_LinearArray"),
                RegisterTransform<RectangleArrayCommand>("rectangle-array", "Description_RectangularArray"),
                RegisterTransform<CircleArrayCommand>("circle-array", "Description_CircularArray"),
                RegisterTransform<DiscreteArrayCommand>("discrete-array", "Description_DiscreteArray"),
                RegisterTransform<FilletCommand>("fillet", "Description_Fillet"),
                RegisterTransform<ChamferCommand>("chamfer", "Description_Chamfer")
            };

        private static readonly IReadOnlyList<Type> CommandTypeList =
            CommandRegistrations.Select(x => x.Type).ToArray();

        private static readonly IReadOnlyList<Type> TransformTypeList =
            TransformRegistrations.Select(x => x.Type).ToArray();

        public static IReadOnlyList<Type> CommandTypes => CommandTypeList;
        public static IReadOnlyList<Type> TransformTypes => TransformTypeList;

        private static ScriptTypeRegistration<BaseCommand> RegisterCommand<T>(
            string typeId,
            CommandCategory category,
            string displayNameKey)
            where T : BaseCommand, new() =>
            new(typeId, typeof(T), () => new T(), category, displayNameKey);

        private static ScriptTypeRegistration<BaseTransformCommand> RegisterTransform<T>(
            string typeId,
            string displayNameKey)
            where T : BaseTransformCommand, new() =>
            new(typeId, typeof(T), () => new T(), CommandCategory.Transform, displayNameKey);
    }
}
