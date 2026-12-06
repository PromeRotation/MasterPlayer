using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// A tower join is an intersection of inverted circles, including the one-circle
// case. Navigation keeps it as a dangerous complement, rather than a safe goal.
internal sealed record BozjaZone(string Key, string Component, DateTime Activation,
    GeometryTemplate? Shape, Vector3 Origin, float Rotation, Vector3[]? Join = null,
    float JoinRadius = 6, bool Goal = false, bool Obstacle = false, Vector3[]? Union = null, bool ExclusiveJoin = false,
    float[]? JoinRadii = null, int GoalPriority = 1)
{
    internal IEnumerable<(Vector3 Center, float Radius)> JoinCircles
        => (Join ?? []).Select((p, i) => (p, JoinRadii?[i] ?? JoinRadius));

    internal float Distance(float x, float z)
    {
        if (Shape is MerchantObjectsStripTemplate merchantStrip) return merchantStrip.Distance(x, z);
        if (Shape is AlthykRiftTemplate rift) return rift.Distance(x, z);
        if (Shape is GladiatorUpdraftTemplate updraft) return updraft.Distance(Origin, x, z);
        if (Shape is ZelessBorderTemplate zelessBorder) return zelessBorder.Distance(x, z);
        if (Shape is SilkieBorderTemplate silkieBorder) return silkieBorder.Distance(x, z);
        if (Shape is SilkieWashTemplate silkieWash) return silkieWash.Distance(x, z);
        if (Shape is GeryonKnockbackTemplate geryon) return geryon.Distance(x, z);
        if (Shape is MokoUnionTemplate mokoUnion) return mokoUnion.Distance(x, z);
        if (Shape is BruteNormalKnockbackTemplate bruteKnockback) return bruteKnockback.Distance(x, z);
        if (Shape is SugarRiverTemplate sugarRiver) return sugarRiver.Distance(x, z);
        if (Shape is DaringKnockbackTemplate daringKnockback) return daringKnockback.Distance(x, z);
        if (Shape is BlackCatKnockbackTemplate blackCatKnockback) return blackCatKnockback.Distance(x, z);
        if (Shape is WindurstSafeWallKnockbackTemplate windurstKb) return windurstKb.Distance(x, z);
        if (Shape is ThaleiaRectLeftRightZKnockbackTemplate thaleiaRectKb) return thaleiaRectKb.Distance(x, z);
        if (Shape is ThaleiaCircleKnockbackTemplate thaleiaCircleKb) return thaleiaCircleKb.Distance(x, z);
        if (Shape is RedGirlSquareFixedDirKnockbackTemplate redGirlKb) return redGirlKb.Distance(x, z);
        if (Shape is ThaleiaBackRectTemplate thaleiaBackRect) return thaleiaBackRect.Distance(Origin, Rotation, x, z);
        if (Shape is WindurstInvertedConeTemplate windurstCone) return windurstCone.Distance(x, z);
        if (Shape is SanDoriaRectKnockbackTemplate sanDoriaRectKb) return sanDoriaRectKb.Distance(x, z);
        if (Shape is SanDoriaPolygonKnockbackTemplate sanDoriaPolyKb) return sanDoriaPolyKb.Distance(x, z);
        if (Shape is DrsPart1Catalog.Drs7KnockbackTemplate drs7Kb) return drs7Kb.Distance(x, z);
        if (Shape is SanDoriaClipperPolygonTemplate sanDoriaPoly) return sanDoriaPoly.Distance(x, z);
        if (Shape is JeunoClipperPolygonTemplate jeunoClipperPoly) return jeunoClipperPoly.Distance(x, z);
        if (Shape is ISbExDistanceTemplate sbExSdf) return sbExSdf.Distance(x, z);
        if (Shape is SanDoriaInvertedCircleTemplate sanDoriaInvCircle) return sanDoriaInvCircle.Distance(x, z);
        if (Shape is SanDoriaTornadoPullTemplate sanDoriaPull) return sanDoriaPull.Distance(x, z);
        if (Shape is JeunoInvertedPolygonTemplate jeunoInvPoly) return jeunoInvPoly.Distance(x, z);
        if (Shape is JeunoInvertedRectTemplate jeunoInvRect) return jeunoInvRect.Distance(x, z);
        if (Shape is JeunoInvertedRectIntersectionTemplate jeunoInvRectInter) return jeunoInvRectInter.Distance(x, z);
        if (Shape is JeunoArcCapsuleTemplate jeunoArc) return jeunoArc.Distance(x, z);
        if (Shape is BozjaDuelInvertedConeIntersectionTemplate duelCones) return duelCones.Distance(x, z);
        if (Shape is MokoSpearTemplate mokoSpear) return mokoSpear.Distance(Origin, Rotation, x, z);
        if (Shape is RokkonMokoBorderTemplate mokoBorder) return mokoBorder.Distance(x, z);
        if (Shape is GoraiBorderTemplate goraiBorder) return goraiBorder.Distance(x, z);
        if (Shape is RokkonYozakuraBorderTemplate yozBorder) return yozBorder.Distance(x, z);
        if (Shape is RokkonYozakuraRootTemplate yozRoot) return yozRoot.Distance(x, z);
        if (Shape is RokkonYozakuraKnockbackTemplate yozKnockback) return yozKnockback.Distance(x, z);
        if (Shape is MerchantSwordRockTemplate swordRock) return swordRock.Distance(x, z);
        if (Shape is MerchantSwordInvertedTemplate swordInverse) return swordInverse.Distance(x, z);
        if (Shape is MerchantDaryaWaveTemplate daryaWave) return daryaWave.Distance(x, z);
        if (Shape is Ad01DaryaTidalWaveTemplate ad01Wave) return ad01Wave.Distance(x, z);
        if (Shape is CrescentBladeCapsuleTemplate blade) return blade.Distance(x, z);
        if (Shape is CrescentPreferenceTemplate preference) return preference.Check(new(x, 0, z)) ? -1 : 1;
        if (Shape is CrescentGemstoneProjectionTemplate gemstone) return gemstone.SourceDistance(x, z);
        if (Shape is ForkedCurseLandingTemplate curse) return curse.SourceDistance(x, z);
        if (Shape is CrescentGustTemplate gust) return gust.SourceDistance(x, z);
        if (Shape is CrescentKnockbackTemplate crescentKb) return crescentKb.SourceDistance(x, z);
        if (Shape is RoleDefenseShelterTemplate defense) return defense.Distance(x, z);
        if (Shape is TturuhhetsoOrbTemplate orb) return orb.Distance(x, z);
        if (Shape is NaldthalChargeNavigationTemplate charge) return charge.Distance(x, z);
        if (Shape is NaldthalFluxShelterTemplate fluxShelter) return fluxShelter.Distance(x, z);
        if (Shape is RhalgrDestroyerBeaconTemplate beacon) return beacon.Distance(x, z);
        if (Shape is AzeymaWardTemplate ward) return ward.Distance(x, z);
        if (Shape is ThaliakTriConeTemplate tri) return tri.Distance(Origin, Rotation, x, z);
        if (Shape is ByregotWarningTemplate warning) return warning.Distance(x, z);
        if (Shape is MateusSnowConesTemplate snowCones) return snowCones.Distance(x, z);
        if (Shape is SuperiorFlightBaitTemplate) return SuperiorFlightBaitTemplate.Distance(x, z);
        if (Shape is SuperiorFlightCenterTemplate strip) return strip.Distance(x, z);
        if (Shape is EngelsTransitionTemplate) return EngelsTransitionTemplate.Distance(x, z);
        if (Shape is CompoundKnockbackTemplate compound) return compound.SourceDistance(x, z);
        if (Shape is KnaveLungeTemplate knave) return knave.Distance(x, z);
        if (Shape is BozjaEnergyTemplate energy) return energy.Distance(x, z);
        if (Shape is BozjaCll1MagnetTemplate cll1Magnet) return cll1Magnet.Distance(x, z);
        if (Shape is BozjaCll1IntersectionTemplate cll1Intersection) return cll1Intersection.Distance(x, z);
        if (Shape is DungeonCrossTemplate cross)
        {
            var (sin, cos) = Math.SinCos(Rotation);
            var dx = x - Origin.X;
            var dz = z - Origin.Z;
            var along = dx * (float)sin + dz * (float)cos;
            var side = dx * (float)cos - dz * (float)sin;
            var pFront = along - cross.Length;
            var pBack = -along - cross.Length;
            var pLeft = side - cross.HalfWidth;
            var pRight = -side - cross.HalfWidth;
            var oFront = side - cross.Length;
            var oBack = -side - cross.Length;
            var oLeft = along - cross.HalfWidth;
            var oRight = -along - cross.HalfWidth;
            var p1 = pFront > pBack ? pFront : pBack;
            var p2 = pLeft > pRight ? pLeft : pRight;
            var p = p1 > p2 ? p1 : p2;
            var o1 = oFront > oBack ? oFront : oBack;
            var o2 = oLeft > oRight ? oLeft : oRight;
            var o = o1 > o2 ? o1 : o2;
            return p < o ? p : o;
        }
        if (Shape is BozjaGauntletWindTemplate gauntletWind) return gauntletWind.Distance(x, z);
        if (Shape is BozjaGauntletArenaTemplate gauntletArena) return gauntletArena.Distance(x, z);
        if (Shape is BozjaDiabloOrbsTemplate orbs) return orbs.Distance(x, z);
        if (Shape is DonutTemplate donut)
        {
            var distanceFromCenter = MathF.Sqrt((x - Origin.X) * (x - Origin.X) + (z - Origin.Z) * (z - Origin.Z));
            return MathF.Max(distanceFromCenter - donut.OuterRadius, donut.InnerRadius - distanceFromCenter);
        }
        if (Shape is BozjaOrderTemplate order) return order.Distance(x, z);
        if (Shape is BozjaQueenChessTemplate chess) return chess.Distance(x, z);
        if (Shape is BozjaSeekerShelterTemplate seekerShelter) return seekerShelter.Distance(x, z);
        if (Shape is BozjaSeekerStackTemplate seekerStack) return seekerStack.Distance(x, z);
        if (Shape is BozjaPhantomShelterTemplate shelter) return shelter.Distance(x, z);
        if (Shape is BozjaPhantomRectTemplate rectangleZone) return rectangleZone.Distance(x, z);
        if (Shape is BozjaDahuClawsTemplate claws) return claws.Distance(x, z);
        if (Shape is CircleTemplate singleCircle && Union == null)
            return MathF.Sqrt((x - Origin.X) * (x - Origin.X) + (z - Origin.Z) * (z - Origin.Z)) - singleCircle.Radius;
        if (Union != null && Shape is CircleTemplate circle)
            return Union.Select(p => MathF.Sqrt((x - p.X) * (x - p.X) + (z - p.Z) * (z - p.Z)) - circle.Radius)
                .DefaultIfEmpty(float.PositiveInfinity).Min();
        if (Shape is BozjaMeteorTemplate meteor) return meteor.Geometry.ForbiddenDistance(x, z);
        if (Shape is BozjaCapsuleTemplate capsule)
            return capsule.Distance(Origin, Rotation, new(x, Origin.Y, z));
        if (Shape is RayRectangleTemplate ray)
        {
            var (sin, cos) = Math.SinCos(Rotation);
            var dx = x - Origin.X;
            var dz = z - Origin.Z;
            var along = dx * (float)sin + dz * (float)cos;
            var side = dx * (float)cos - dz * (float)sin;
            return MathF.Max(MathF.Max(along - ray.Length, -along),
                MathF.Max(side - ray.MaxLocalX, ray.MinLocalX - side));
        }
        if (Shape is RectangleTemplate rectangle)
        {
            var (sin, cos) = Math.SinCos(Rotation);
            var dx = x - Origin.X;
            var dz = z - Origin.Z;
            var along = dx * (float)sin + dz * (float)cos;
            var side = dx * (float)cos - dz * (float)sin;
            return MathF.Max(MathF.Abs(along) - rectangle.Length * .5f,
                MathF.Abs(side) - rectangle.Width * .5f);
        }
        if (Shape is PtDonutSectorTemplate sector)
        {
            var half = sector.Angle * .5f;
            var factor = half > MathF.PI * .5f ? -1f : 1f;
            var a90 = 90f * (MathF.PI / 180f);
            var (leftSin, leftCos) = Math.SinCos(Rotation + half + a90);
            var (rightSin, rightCos) = Math.SinCos(Rotation - half - a90);
            var dx = x - Origin.X;
            var dz = z - Origin.Z;
            var radial = MathF.Sqrt(dx * dx + dz * dz);
            var outer = radial - sector.Outer;
            var inner = sector.Inner - radial;
            var left = dx * (factor * (float)leftSin) + dz * (factor * (float)leftCos);
            var right = dx * (factor * (float)rightSin) + dz * (factor * (float)rightCos);
            var ring = outer > inner ? outer : inner;
            var cone = factor * (left > right ? left : right);
            return ring > cone ? ring : cone;
        }
        if (Shape is FanTemplate fan)
        {
            var half = fan.AngleRadians * .5f;
            var factor = half > MathF.PI * .5f ? -1f : 1f;
            var (leftSin, leftCos) = Math.SinCos(Rotation + half);
            var (rightSin, rightCos) = Math.SinCos(Rotation - half);
            var dx = x - Origin.X;
            var dz = z - Origin.Z;
            var left = dx * (factor * (float)leftCos) + dz * (-factor * (float)leftSin);
            var right = dx * (-factor * (float)rightCos) + dz * (factor * (float)rightSin);
            var side = factor * (left > right ? left : right);
            var outer = MathF.Sqrt(dx * dx + dz * dz) - fan.Radius;
            return outer > side ? outer : side;
        }
        var distance = JoinRadii != null ? float.MinValue : float.NegativeInfinity;
        var minAbs = float.MaxValue;
        var insideCount = 0;
        foreach (var (center, radius) in JoinCircles)
        {
            var dx = x - center.X;
            var dz = z - center.Z;
            var d = radius - MathF.Sqrt(dx * dx + dz * dz);
            if (JoinRadii != null)
            {
                // SDIntersection ignores a NaN child and starts at MinValue.
                if (d > distance) distance = d;
            }
            else distance = MathF.Max(distance, d);
            if (d >= 0) ++insideCount;
            minAbs = MathF.Min(minAbs, MathF.Abs(d));
        }
        // Raw SDOutsideOfUnion is kept separate from the bridge's accepted
        // goal union. Do not reuse the adapted geometry as its source oracle.
        if ((Goal || ExclusiveJoin) && Join is { Length: > 1 }) return insideCount == 1 ? minAbs : -minAbs;
        return distance;
    }

    internal IEnumerable<IGeometryShape> Convert(Vector3 center, float radius)
    {
        if (Shape is BruteNormalKnockbackTemplate bruteKnockback) return [bruteKnockback.Resolve(center, 0, null)];
        if (Shape is SugarRiverTemplate sugarRiver) return sugarRiver.Convert(center.Y);
        if (Shape is Ad01DaryaTidalWaveTemplate ad01Wave) return [ad01Wave.Resolve(center, 0, null)];
        if (Shape is DaringKnockbackTemplate daringKnockback) return [daringKnockback.Resolve(center, 0, null)];
        if (Shape is BlackCatKnockbackTemplate blackCatKnockback) return [blackCatKnockback.Resolve(center, 0, null)];
        if (Shape is WindurstSafeWallKnockbackTemplate windurstKb) return [windurstKb.Resolve(center, 0, null)];
        if (Shape is ThaleiaRectLeftRightZKnockbackTemplate thaleiaRectKb) return [thaleiaRectKb.Resolve(center, 0, null)];
        if (Shape is ThaleiaCircleKnockbackTemplate thaleiaCircleKb) return [thaleiaCircleKb.Resolve(center, 0, null)];
        if (Shape is RedGirlSquareFixedDirKnockbackTemplate redGirlKb) return [redGirlKb.Resolve(center, 0, null)];
        if (Shape is DrsPart1Catalog.Drs7KnockbackTemplate drs7Kb) return [drs7Kb.Resolve(center, 0, null)];
        if (Shape is WindurstInvertedConeTemplate windurstCone) return [windurstCone.Resolve(center, 0, null)];
        if (Shape is MokoSpearTemplate mokoSpear) return [mokoSpear.Resolve(Origin with { Y = center.Y }, Rotation, null)];
        if (Shape is MokoUnionTemplate mokoUnion) return mokoUnion.Convert(center, radius);
        if (Shape is RoleDefenseShelterTemplate defense) return defense.Convert(center.Y);
        if (Shape is NaldthalFluxShelterTemplate fluxShelter) return [fluxShelter.Resolve(center, 0, null)];
        if (Shape is MateusSnowConesTemplate snowCones) return snowCones.Convert(center, radius);
        if (Shape is EngelsTransitionTemplate) return EngelsTransitionTemplate.Convert(center, radius);
        if (Shape is RokkonYozakuraKnockbackTemplate or MerchantSwordRockTemplate or MerchantSwordInvertedTemplate) return GeometryGridSampler.Sample(center, radius, Distance);
        if (Shape is BozjaEnergyTemplate) return GeometryGridSampler.Sample(center, radius, Distance);
        if (Shape is BozjaCll1IntersectionTemplate cll1Intersection) return cll1Intersection.Convert(center, radius);
        if (Shape is BozjaGauntletWindTemplate gauntletWind) return gauntletWind.Convert(center, radius);
        // The source ring has a safe inner square. The old bridge's custom
        // polygon converter dropped holes; keep the actual source geometry.
        if (Shape is BozjaGauntletArenaTemplate gauntletArena) return [gauntletArena.Resolve(center, 0, null)];
        if (Shape is BozjaDiabloOrbsTemplate orbs) return orbs.Convert(center, radius);
        if (Shape is BozjaOrderTemplate order)
            return order.Inverted ? GeometryGridSampler.Sample(center, radius, order.Distance)
                : order.Resolve(Origin with { Y = center.Y }, 0, null).GetContours().Select(c => (IGeometryShape)new WorldPolygonGeometry(c));
        if (Shape is BozjaQueenChessTemplate chess) return chess.Convert(center, radius);
        if (Shape is DungeonCrossTemplate cross)
        {
            var (sin, cos) = Math.SinCos(Rotation);
            var rotation = MathF.Atan2((float)sin, (float)cos);
            return [new RectangleGeometry(Origin with { Y = center.Y }, rotation, 2 * cross.HalfWidth, 2 * cross.Length),
                new RectangleGeometry(Origin with { Y = center.Y }, rotation + MathF.PI / 2, 2 * cross.HalfWidth, 2 * cross.Length)];
        }
        if (Shape is BozjaSeekerShelterTemplate seekerShelter) return seekerShelter.Convert(center, radius);
        if (Shape is BozjaSeekerStackTemplate seekerStack) return seekerStack.Convert(center.Y);
        if (Shape is BozjaPhantomShelterTemplate shelter) return shelter.Convert(center, radius);
        if (Shape is BozjaPhantomArenaTemplate arena) return arena.Convert(center.Y);
        if (Union != null && Shape is CircleTemplate circle)
            return Union.Select(p => (IGeometryShape)new CircleGeometry(p with { Y = center.Y }, circle.Radius));
        if (Shape is BozjaDahuClawsTemplate claws) return claws.Convert(center, radius);
        if (Shape is BozjaMeteorTemplate) return GeometryGridSampler.Sample(center, radius, Distance);
        // An unclamped source Asin can produce NaN for a nearby bait buddy.
        // The existing bridge samples that empty SDF; it does not invent a cone.
        if (Shape is FanTemplate fan && !float.IsFinite(fan.AngleRadians)) return [];
        if (Shape is FanTemplate cone) return ConvertCone(cone, center, radius);
        return Shape is RayRectangleTemplate { Length: <= 0 } ? GeometryGridSampler.Sample(center, radius, Distance)
            : Join == null ? [Shape!.Resolve(Origin with { Y = center.Y }, Rotation, null)]
            : Goal ? JoinCircles.Select(c => (IGeometryShape)new CircleGeometry(c.Center with { Y = center.Y }, c.Radius))
            : GeometryGridSampler.Sample(center, radius, Distance);
    }

    private IEnumerable<IGeometryShape> ConvertCone(FanTemplate cone, Vector3 center, float sampleRadius)
        => TryDirectCone(cone, center.Y) is { } direct ? [direct] : GeometryGridSampler.Sample(center, sampleRadius, Distance);

    internal IGeometryShape? TryDirectCone(FanTemplate cone, float y)
    {
        var half = cone.AngleRadians * .5f;
        var factor = half > MathF.PI * .5f ? -1f : 1f;
        var (leftSin, leftCos) = Math.SinCos(Rotation + half);
        var (rightSin, rightCos) = Math.SinCos(Rotation - half);
        var nlX = factor * (float)leftCos;
        var nlZ = -factor * (float)leftSin;
        var nrX = -factor * (float)rightCos;
        var nrZ = factor * (float)rightSin;
        var u1x = -factor * nlZ;
        var u1z = factor * nlX;
        var u2x = factor * nrZ;
        var u2z = -factor * nrX;
        var bisectX = u1x + u2x;
        var bisectZ = u1z + u2z;
        // Exactly 180 degrees cannot recover a bisector in the existing
        // bridge, so it uses the finite SDF sampler instead of a direct cone.
        if (bisectX * bisectX + bisectZ * bisectZ <= 1e-12f)
            return null;
        if (factor < 0)
        {
            bisectX = -bisectX;
            bisectZ = -bisectZ;
        }
        var direction = MathF.Atan2(bisectX, bisectZ);
        var recovered = MathF.Atan2(u1x, u1z) - direction;
        while (recovered < -MathF.PI) recovered += MathF.Tau;
        while (recovered > MathF.PI) recovered -= MathF.Tau;
        recovered = MathF.Abs(recovered);
        return recovered > 1e-4f && recovered <= MathF.PI && cone.Radius > 0
            ? new FanGeometry(Origin with { Y = y }, direction, cone.Radius, MathF.Min(2 * recovered, 2 * MathF.PI))
            : null;
    }
}
