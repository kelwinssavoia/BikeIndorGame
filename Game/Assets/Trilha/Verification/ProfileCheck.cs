#if TRILHA_CHECK || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        IEnumerator CheckProfiles(Gamepad pad,string folder)
        {
            IEnumerator Press(GamepadButton button)
            {
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(button));
                yield return null;
                InputSystem.QueueStateEvent(pad,new GamepadState());
                yield return null;
            }

            IEnumerator Choose(int button)
            {
                yield return null;
                for(int n=0;selected!=button && n<buttonCount;n++)
                {
                    var move = GamepadButton.DpadDown;
                    var current = menuButtons[selected];
                    var goal = menuButtons[button];
                    if (current.y == goal.y && (page != Page.ProfileEditor || selected > lastStepper))
                        move = current.x < goal.x ? GamepadButton.DpadRight : GamepadButton.DpadLeft;
                    yield return Press(move);
                }
                if(selected!=button) throw new InvalidOperationException("Botão do perfil inacessível");
                yield return Press(GamepadButton.South);
            }

            folder = Path.Combine(folder, "Elenco");
            Directory.CreateDirectory(folder);
            IEnumerator Capture(string name)
            {
                yield return null;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
                yield return new WaitForSecondsRealtime(.15f);
            }

            void CheckModel(Transform root, string rider, string bike, bool custom)
            {
                var skin = root.GetComponentsInChildren<SkinnedMeshRenderer>().Single();
                if (skin.name != rider || skin.bones.Length != 18 || !skin.sharedMaterial.GetTexture("_Uniforms") ||
                    !skin.sharedMaterial.GetTexture("_KitRegions") || skin.sharedMaterial.IsKeywordEnabled("RIDER_KIT") != custom)
                    throw new InvalidOperationException("Ciclista ou roupa incorreta: " + rider);
                var parts = root.Find(bike)?.GetComponentsInChildren<MeshRenderer>();
                if (parts == null || parts.Length != 7 || parts.Any(p => p.sharedMaterial.shader != skin.sharedMaterial.shader ||
                    p.sharedMaterial.IsKeywordEnabled("RIDER_KIT") != custom))
                    throw new InvalidOperationException("Bicicleta incorreta: " + bike);
            }

            IEnumerator CheckRider(string model, string bike, bool custom)
            {
                BeginNeon(NeonPlay.Notes);
                yield return null;
                CheckModel(cyclist.Frame, model, bike, custom);
                if (custom) yield return Capture("ciclista-orla");
                EndNeon("Verificação de perfil");
                Go(Page.Home);
            }

            yield return new WaitForSecondsRealtime(.5f);
            var original=P.id;
            yield return Choose(5); // Home → perfis.
            yield return Choose(2); // Criar, com um perfil existente.
            if(page!=Page.ProfileEditor || !creatingProfile) throw new InvalidOperationException("Criação inacessível");
            draft = "Lia";
            yield return Capture("original");
            for (int i = 1; i < RiderCatalog.All.Length; i++)
            {
                yield return Choose(1);
                var entry = RiderCatalog.All[i];
                yield return Capture(entry.Code);
                CheckModel(fitting.Frame, entry.Code, "B" + entry.Number, false);
            }
            for (int i = 0; i < 3; i++) yield return Press(GamepadButton.DpadLeft);
            if (draftCharacter != RiderCharacter.Isa) throw new InvalidOperationException("Escolha feminina");
            yield return Choose(2); // Aurora independente da Isa.
            yield return Choose(3); // Pintura do quadro.
            yield return Choose(4); // Conjunto do Davi.
            yield return Choose(5); // Camisa do Caio.
            yield return Choose(7);
            yield return Choose(7); // Bermuda do Bento.
            yield return Choose(8);
            yield return Choose(10);
            yield return Choose(10);
            yield return Choose(12);
            if (draftKit.jerseyStyle != 2 || draftKit.shortsStyle != 3 || draftKit.helmetStyle != 1 ||
                draftKit.jersey != 0 || draftKit.shorts != 1 || draftKit.shoes != 2 || draftKit.helmet != 1 ||
                draftBike != 6 || draftPaint != 1)
                throw new InvalidOperationException("Peças e bike não são independentes");
            yield return Capture("escolha-ciclista");
            CheckModel(fitting.Frame, "F15", "B28", true);
            yield return Choose(17);
            yield return Capture("lateral");
            yield return Choose(18);
            yield return Capture("costas");
            yield return Choose(19);
            yield return Capture("rosto");
            yield return Choose(15);
            string lia = P.id;
            var disk = new Records(records.Folder);
            if (lia == original || !disk.Current.kit.Equals(draftKit) || disk.Current.name != "Lia" ||
                disk.Current.character != RiderCharacter.Isa || disk.Current.bicycle != 6 || disk.Current.bikePaint != 1)
                throw new InvalidOperationException("Novo perfil ausente no disco");
            CheckModel(cyclist.Frame, "F15", "B28", true);
            yield return Choose(2);
            yield return Choose(1);
            yield return Choose(13);
            yield return Capture("restaurar");
            CheckModel(fitting.Frame, "F28", "B28", false);
            yield return Choose(14);
            if (P.kit.jerseyStyle != 2 || P.character != RiderCharacter.Isa || P.bicycle != 6)
                throw new InvalidOperationException("Cancelar alterou o perfil");
            yield return Choose(2);
            draft = "Lia Sol";
            yield return Choose(2);
            yield return Choose(15);
            disk = new Records(records.Folder);
            if (disk.Current.id != lia || disk.Current.name != "Lia Sol" || disk.Current.character != RiderCharacter.Isa ||
                disk.Current.bicycle != 7 || disk.Current.kit.jerseyStyle != 2)
                throw new InvalidOperationException("Edição não preservou a identidade do perfil");
            CheckModel(cyclist.Frame, "F15", "B43", true);
            CloseProfiles();
            yield return Capture("menu");
            OpenCoast();
            StartCoast();
            yield return null;
            CheckModel(cyclist.Frame, "F15", "B43", true);
            if (race.Field.Select(b => b.Character).Distinct().Count() != race.Field.Length)
                throw new InvalidOperationException("Personagem duplicado no pelotão");
            yield return Capture("pelotao");
            Go(Page.Home);
            yield return null;
            var fall = cyclist.Fall(ride);
            var fallen = GameObject.Find("Queda");
            if (fall.BodyCount != 11 || fallen.GetComponentInChildren<SkinnedMeshRenderer>().name != "F15" ||
                !fallen.transform.Find("Bicicleta/B43(Clone)/Frame"))
                throw new InvalidOperationException("Queda sem a bicicleta ou sem a ciclista equipada");
            yield return new WaitForFixedUpdate();
            fall.Dispose();
            cyclist.Restore();
            OpenMusicMenu();
            yield return CheckRider("F15", "B43", true);
            OpenMusicMenu();
            yield return Choose(2); // Perfis a partir do Circuito Neon.
            yield return Choose(0); // Reativar o primeiro perfil.
            CloseProfiles();
            if(page!=Page.Music || P.id!=original || !P.kit.Equals(default(RiderKit))) throw new InvalidOperationException("Retorno ao piloto");
            yield return CheckRider("M07", "B07", false);
            disk=new Records(records.Folder);
            if(disk.Current.id!=original || disk.Data.results.Count(r=>r.profile==lia)!=1 ||
                disk.Data.results.Count(r=>r.profile==original)!=1)
                throw new InvalidOperationException("Resultados misturados entre perfis");
            File.WriteAllText(Path.Combine(folder,"perfis.txt"),"Perfis, persistência, peças, pintura, troca de bike, restauração, cancelamento, trilha, orla e históricos separados passaram.");
            Application.Quit();
        }
    }
}
#endif
