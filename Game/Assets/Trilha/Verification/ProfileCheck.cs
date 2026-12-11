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
                    yield return Press(GamepadButton.DpadDown);
                if(selected!=button) throw new InvalidOperationException("Botão do perfil inacessível");
                yield return Press(GamepadButton.South);
            }

            IEnumerator CheckRider(string model)
            {
                yield return PrepareMusic(true);
                yield return null;
                var skin=GetComponentsInChildren<SkinnedMeshRenderer>().Single(s=>s.sharedMaterial.shader.name=="Trilha/Acabamento noturno");
                if(!skin.transform.IsChildOf(transform) || skin.GetComponentsInParent<Transform>().All(t=>t.name!=model+"(Clone)"))
                    throw new InvalidOperationException("Personagem incorreto na orla: "+model);
                if(!skin.sharedMaterial.GetTexture("_KitRegions") ||
                    skin.sharedMaterial.IsKeywordEnabled("RIDER_KIT") != (model=="RiderWoman"))
                    throw new InvalidOperationException("Uniforme incorreto na partida");
                if(model=="RiderWoman") ScreenCapture.CaptureScreenshot(Path.Combine(folder,"ciclista-orla.png"));
                yield return new WaitForSecondsRealtime(.2f);
                EndNeon("Verificação de perfil");
                Go(Page.Home);
            }

            yield return new WaitForSecondsRealtime(.5f);
            var original=P.id;
            yield return Choose(3); // Home → perfis.
            yield return Choose(2); // Criar, com um perfil existente.
            if(page!=Page.ProfileEditor || !creatingProfile) throw new InvalidOperationException("Criação inacessível");
            draft="Lia";
            yield return Choose(1); // Mulher.
            if(draftCharacter!=RiderCharacter.Woman) throw new InvalidOperationException("Escolha feminina");
            for(int part=3;part<=6;part++) yield return Choose(part);
            yield return Choose(3);
            yield return Choose(5);
            yield return Choose(5);
            if(draftKit.jersey!=2 || draftKit.shorts!=1 || draftKit.shoes!=3 || draftKit.helmet!=1)
                throw new InvalidOperationException("Cores das peças não são independentes");
            yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"escolha-ciclista.png"));
            yield return new WaitForSecondsRealtime(.15f);
            yield return Choose(8);
            string lia=P.id;
            var disk=new Records(records.Folder);
            if(lia==original || !disk.Current.kit.Equals(draftKit) || disk.Current.name!="Lia" || disk.Current.character!=RiderCharacter.Woman)
                throw new InvalidOperationException("Novo perfil ausente no disco");
            yield return Choose(2); // Editar o segundo perfil, depois cancelar.
            yield return Choose(0);
            yield return Choose(3);
            yield return Choose(9);
            yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"rosto.png"));
            yield return new WaitForSecondsRealtime(.2f);
            yield return Choose(7);
            if(P.kit.jersey!=2 || P.character!=RiderCharacter.Woman) throw new InvalidOperationException("Cancelar alterou o perfil");
            yield return Choose(2);
            draft="Lia Sol";
            yield return Choose(8);
            disk=new Records(records.Folder);
            if(disk.Current.id!=lia || disk.Current.name!="Lia Sol" || disk.Current.character!=RiderCharacter.Woman)
                throw new InvalidOperationException("Edição não preservou a identidade do perfil");
            CloseProfiles();
            OpenMusicMenu();
            yield return CheckRider("RiderWoman");
            OpenMusicMenu();
            yield return Choose(1); // Perfis a partir do piloto.
            yield return Choose(0); // Reativar o primeiro perfil.
            CloseProfiles();
            if(page!=Page.Music || P.id!=original || !P.kit.Equals(default(RiderKit))) throw new InvalidOperationException("Retorno ao piloto");
            yield return CheckRider("Rider");
            disk=new Records(records.Folder);
            if(disk.Current.id!=original || disk.Data.results.Count(r=>r.profile==lia)!=1 ||
                disk.Data.results.Count(r=>r.profile==original)!=1)
                throw new InvalidOperationException("Resultados misturados entre perfis");
            File.WriteAllText(Path.Combine(folder,"perfis.txt"),"Criação, edição, escolha, cancelamento, troca, persistência, ciclistas na orla e históricos separados passaram.");
            Application.Quit();
        }
    }
}
#endif
