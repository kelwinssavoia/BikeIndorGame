using UnityEngine;

namespace Trilha
{
    // The seven FBX objects use metre units, with their origins on the axes of rotation.
    sealed class MountedBike
    {
        readonly Transform frame;
        readonly Transform[] wheels = new Transform[2], cranks = new Transform[2];
        readonly Quaternion[] wheelRest = new Quaternion[2], crankRest = new Quaternion[2];
        readonly Vector3[] pedalRest = new Vector3[2];
        readonly Material night = new Material(Resources.Load<Shader>("Neon/NightFinish"));
        readonly Material day = new Material(Resources.Load<Shader>("SerraFinish"));
        MeshRenderer[] parts;
        RiderCatalog current;
        bool nightLight;
        public readonly Transform[] Pedals = new Transform[2];
        public GameObject Model { get; private set; }

        public MountedBike(Transform parent) => frame = parent;

        public void Equip(RiderCatalog entry, int paint)
        {
            if (entry != current)
            {
                if (Model)
                {
                    Model.SetActive(false);
                    if (Application.isPlaying) Object.Destroy(Model);
                    else Object.DestroyImmediate(Model);
                }
                current = entry;
                string path = entry.BikePath;
                Model = Object.Instantiate(Resources.Load<GameObject>(path), frame, false);
                Model.name = "B" + entry.Number;
                parts = Model.GetComponentsInChildren<MeshRenderer>();
                var root = Model.transform;
                for (int i = 0; i < 2; i++)
                {
                    string side = i == 0 ? "Left" : "Right";
                    wheels[i] = root.Find(i == 0 ? "FrontWheel" : "RearWheel");
                    cranks[i] = root.Find("Crank" + side);
                    Pedals[i] = root.Find("Pedal" + side);
                    wheelRest[i] = wheels[i].localRotation;
                    crankRest[i] = cranks[i].localRotation;
                    pedalRest[i] = Pedals[i].localPosition - cranks[i].localPosition;
                }
                NightMaterials.Bind(night, path);
                NightMaterials.Bind(day, path);
                day.SetTexture("_KitRegions", Resources.Load<Texture2D>(path + "Kit"));
                night.SetTexture("_KitRegions", day.GetTexture("_KitRegions"));
                UpdateFinish();
            }
            // The frame's enamel occupies the red channel of BikeKit.
            var finish = new RiderKit { jersey = paint };
            finish.Apply(day);
            finish.Apply(night);
        }

        void UpdateFinish()
        {
            foreach (var part in parts) part.sharedMaterial = nightLight ? night : day;
        }

        public void SetNight(bool enabled)
        {
            if (nightLight == enabled) return;
            nightLight = enabled;
            UpdateFinish();
        }

        public void Spin(float wheel, float crank)
        {
            var roll = Quaternion.AngleAxis(wheel, Vector3.right);
            var drive = Quaternion.AngleAxis(crank, Vector3.right);
            for (int i = 0; i < 2; i++)
            {
                wheels[i].localRotation = roll * wheelRest[i];
                cranks[i].localRotation = drive * crankRest[i];
                // Keep the platform level, even as its centre orbits the bottom bracket.
                Pedals[i].localPosition = cranks[i].localPosition + drive * pedalRest[i];
            }
        }
    }
}
