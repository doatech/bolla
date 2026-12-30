using System;
using System.Threading.Tasks;
using Bolla.Core;
using Dalamud.Interface.Textures.TextureWraps;

namespace Bolla.Ui;

// The themes made of the player's own picture and banner. Worked out once for each link, in the background, from the picture that is already loaded.
internal sealed class PictureLooks
{
    // Enough for the main colours.
    private const int Size = 64;
    public const int Bgra = 87; // DXGI_FORMAT_B8G8R8A8_UNORM

    // Themes: those of the picture before, until the new one is read.
    private (string Link, Task<Theme[]> Reading, Theme[] Themes) avatar = ("", Task.FromResult<Theme[]>([]), []), banner = ("", Task.FromResult<Theme[]>([]), []);

    public Theme[] Avatar { get; private set; } = [];
    public Theme[] Banner { get; private set; } = [];
    public bool Any => Avatar.Length + Banner.Length > 0;

    // Once in every frame that shows them.
    public void Refresh(Profile profile, Pictures pictures)
    {
        Avatar = Of(ref avatar, profile.Avatar, pictures.Avatar(profile, PictureUse.Portrait));
        Banner = Of(ref banner, profile.Banner, pictures.Banner(profile));
    }

    // picture: null while there is none, or none may be shown.
    private static Theme[] Of(ref (string Link, Task<Theme[]> Reading, Theme[] Themes) known, string link, IDalamudTextureWrap? picture)
    {
        if (picture is null) return [];
        if (known.Link != link) (known.Link, known.Reading) = (link, ReadAsync(picture));
        if (known.Reading.IsCompletedSuccessfully) known.Themes = known.Reading.Result;
        return known.Themes;
    }

    private static async Task<Theme[]> ReadAsync(IDalamudTextureWrap picture)
    {
        try
        {
            var (kind, bytes) = await Plugin.Readback.GetRawImageAsync(picture, new() { NewWidth = Size, NewHeight = Size, DxgiFormat = Bgra }, leaveWrapOpen: true);
            // What comes after it can still be on the game's thread.
            return await Task.Run(() => PictureThemes.Of(kind.Width, kind.Height, kind.Pitch, bytes));
        }
        catch (Exception e)
        {
            Plugin.Log.Warning(e, "Could not read the colours of a picture");
            return [];
        }
    }
}
