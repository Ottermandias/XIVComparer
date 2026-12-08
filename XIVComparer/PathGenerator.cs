using System.Collections.Generic;
using Penumbra.GameData.Data;
using Penumbra.GameData.Enums;
using Penumbra.GameData.Structs;

namespace XIVComparer;

public static class PathGenerator
{
    private static readonly IReadOnlyList<GenderRace> DefaultRaceCodes =
    [
        GenderRace.MidlanderMale, GenderRace.MidlanderFemale, GenderRace.HighlanderMale, GenderRace.HighlanderFemale, GenderRace.ElezenMale,
        GenderRace.ElezenFemale, GenderRace.MiqoteMale, GenderRace.MiqoteFemale, GenderRace.RoegadynMale, GenderRace.RoegadynFemale,
        GenderRace.LalafellMale, GenderRace.LalafellFemale, GenderRace.AuRaMale, GenderRace.AuRaFemale, GenderRace.HrothgarMale,
        GenderRace.HrothgarFemale, GenderRace.VieraMale, GenderRace.VieraFemale,
    ];

    public static IEnumerable<string> GenerateFaceFiles()
    {
        foreach (var gr in DefaultRaceCodes)
        {
            for (var clan = 0; clan < 2; ++clan)
            {
                for (var face = 1; face < 11; ++face)
                {
                    var id = (PrimaryId)(clan * 100 + face);
                    yield return GamePaths.Mdl.Customization(gr, BodySlot.Face, id, CustomizationType.Face);

                    var materialFile = $"/mt_c{gr.ToRaceCode()}f{id.Id:D4}_fac_";
                    yield return GamePaths.Mtrl.Customization(gr, BodySlot.Face, id, materialFile + "a.mtrl", out _, out _);

                    if (gr is GenderRace.AuRaMale or GenderRace.AuRaFemale)
                    {
                        yield return GamePaths.Mtrl.Customization(gr, BodySlot.Face, id, materialFile + "b.mtrl", out _, out _);
                        yield return GamePaths.Mtrl.Customization(gr, BodySlot.Face, id, materialFile + "c.mtrl", out _, out _);
                    }
                }
            }
        }
    }
}
