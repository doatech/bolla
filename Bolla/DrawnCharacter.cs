using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using Bolla.Core;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Graphics.Scene;
using FFXIVClientStructs.Havok.Animation.Rig;
using FFXIVClientStructs.Havok.Common.Base.Math.Vector;

namespace Bolla;

// Reads how tall a player is drawn. Only for one that is drawn, on the game thread, and it only reads.
public static unsafe class DrawnCharacter
{
    private readonly record struct Bones(int Count, int Head, int Foot, int[] Links);

    // Found once for every kind of skeleton in the game's memory. That memory may be used for another one later, so it is checked again.
    private static readonly Dictionary<nint, Bones> known = [];

    // Null when it isn't drawn as a person: transformed, or still loading.
    public static DrawnBody? Read(IGameObject obj)
    {
        var character = (Character*)obj.Address;
        if (character == null) return null;
        var drawn = character->DrawObject;
        if (drawn == null || drawn->GetObjectType() != ObjectType.CharacterBase) return null;
        var model = (CharacterBase*)drawn;
        if (model->GetModelType() != CharacterBase.ModelType.Human) return null;
        var skeleton = model->Skeleton;
        if (skeleton == null || skeleton->PartialSkeletonCount == 0 || skeleton->PartialSkeletons == null) return null;
        // The first part is the body, without face and hair.
        var pose = skeleton->PartialSkeletons[0].GetHavokPose(0);
        if (pose == null || pose->Skeleton == null || BonesOf(pose->Skeleton) is not { } bones) return null;
        if (pose->ModelPose.Data == null || pose->ModelPose.Length != bones.Count) return null;

        float now = 0f, made = 0f;
        foreach (var bone in bones.Links)
        {
            now += Vector3.Distance(At(pose->ModelPose.Data[bone].Translation), At(pose->ModelPose.Data[pose->Skeleton->ParentIndices.Data[bone]].Translation));
            made += At(pose->Skeleton->ReferencePose.Data[bone].Translation).Length();
        }
        // Has the size from the race and height in it, times what other plugins set for the whole body. What the game itself sets is no change.
        float scale = skeleton->Transform.Scale.Y, set = MathF.Abs(drawn->Scale.Y - character->Scale) < 0.001f ? 1f : drawn->Scale.Y;
        var size = scale / set;
        var (look, real) = (((Human*)model)->Customize, character->DrawData.CustomizeData);
        var otherRace = look.Tribe != real.Tribe || look.Sex != real.Sex || look.BodyType != real.BodyType;
        var otherSize = !otherRace && look.Height != real.Height;
        if (otherSize)
        {
            // The game's own size for them. Without it, how someone of another race is treated is close too.
            if (Size(look) is { } shown && MathF.Abs(shown - size) < 0.02f && Size(real) is { } own) size = own;
            else otherRace = true;
        }
        return new DrawnBody(now * scale, made * size, otherRace, otherSize || set != 1f, character->Mode == CharacterModes.Normal, look.Race * 2 + look.Sex);
    }

    // Off the game thread. Until it is there nobody's size is known.
    private static readonly Task<byte[]> sizes = Task.Run(() => Plugin.Data.GetFile(RaceSizes.File)?.Data ?? []);

    private static float? Size(in CustomizeData of) => sizes.IsCompletedSuccessfully ? RaceSizes.Of(sizes.Result, of.Tribe, of.Sex, of.Height) : null;

    private static Vector3 At(in hkVector4f v) => new(v.X, v.Y, v.Z);

    private static Bones? BonesOf(hkaSkeleton* skeleton)
    {
        var count = skeleton->Bones.Length;
        if (count <= 0 || skeleton->Bones.Data == null || skeleton->ParentIndices.Data == null || skeleton->ParentIndices.Length != count
            || skeleton->ReferencePose.Data == null || skeleton->ReferencePose.Length != count) return null;
        if (known.TryGetValue((nint)skeleton, out var bones) && bones.Count == count
            && IsNamed(skeleton, bones.Head, "j_kao"u8) && IsNamed(skeleton, bones.Foot, "j_asi_d_l"u8)) return bones;

        int head = -1, foot = -1;
        for (var i = 0; i < count && (head < 0 || foot < 0); i++)
        {
            if (head < 0 && IsNamed(skeleton, i, "j_kao"u8)) head = i;
            else if (foot < 0 && IsNamed(skeleton, i, "j_asi_d_l"u8)) foot = i;
        }
        if (head < 0 || foot < 0 || BodyHeight.Bones(new ReadOnlySpan<short>(skeleton->ParentIndices.Data, count), head, foot) is not { } links) return null;
        if (known.Count > 100) known.Clear();
        return known[(nint)skeleton] = new Bones(count, head, foot, links);
    }

    private static bool IsNamed(hkaSkeleton* skeleton, int bone, ReadOnlySpan<byte> name)
    {
        // The lowest bit is a mark of the game's.
        var text = (byte*)((nint)skeleton->Bones.Data[bone].Name.StringAndFlag & ~1);
        if (text == null) return false;
        for (var i = 0; i < name.Length; i++)
            if (text[i] != name[i]) return false;
        return text[name.Length] == 0;
    }
}
