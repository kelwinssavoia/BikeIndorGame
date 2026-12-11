namespace Trilha
{
    // Values 0 and 1 are the two choices stored by the original profile format.
    public enum RiderCharacter { Davi = 0, Isa = 1, Caio = 2, Bento = 3, Raul = 4, Bia = 5, Yumi = 6, Joana = 7 }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class RiderCatalog
    {
        // This order also identifies rows in the wardrobe textures exported from Elenco.blend.
        public static readonly RiderCatalog[] All =
        {
            new(RiderCharacter.Davi,  "M07", "Serra",   "MTB"),
            new(RiderCharacter.Caio,  "M12", "Vértice", "Estrada"),
            new(RiderCharacter.Bento, "M24", "Faísca",  "Enduro"),
            new(RiderCharacter.Raul,  "M36", "Duna",    "Gravel"),
            new(RiderCharacter.Isa,   "F15", "Maré",    "Urbana"),
            new(RiderCharacter.Bia,   "F28", "Aurora",  "Contrarrelógio"),
            new(RiderCharacter.Yumi,  "F43", "Sakura",  "Fixa"),
            new(RiderCharacter.Joana, "F58", "Cerrado", "Fat bike")
        };

        public readonly RiderCharacter Character;
        public readonly string Code, Number, Bike, Category;
        public string RiderPath => "Elenco/Ciclistas/" + Code + "/Rider";
        public string BikePath => "Elenco/Bikes/B" + Number + "/Bike";

        RiderCatalog(RiderCharacter character, string code, string bike, string category)
        {
            Character = character;
            Code = code;
            Number = code.Substring(1);
            Bike = bike;
            Category = category;
        }

        public static int Index(RiderCharacter character)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Character == character) return i;
            return 0;
        }

        // Zero follows the rider. Explicit choices 1–8 remain fixed when changing rider.
        public static int Choice(int value) => value > 0 && value <= All.Length ? value : 0;
        public static RiderCatalog Resolve(RiderCharacter character, int choice = 0) =>
            All[Choice(choice) == 0 ? Index(character) : choice - 1];
    }
}
