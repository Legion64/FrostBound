using Il2Cpp;
using Il2CppRewired;
using Il2CppSystem;
using Il2CppSystem.Linq;
using Il2CppTLD.PDID;
using FrostBound;
using FrostBoundServer;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using static FrostBoundServer.DataStr;

namespace FrostBoundClient
{
    public class PropsManager
    {
        public static void HandlePropSpawn(DataStr.PropData PropData)
        {

            GameObject ExistingProp = PdidTable.GetGameObject(PropData.guid);

            if (ExistingProp)
            {
                ExistingProp.transform.position = PropData.position.GetVector3Unity();
                ExistingProp.transform.rotation = PropData.rotation.GetQuaternionUnity();
                return;
            }


            GameObject Reference;

            if (PropData.frombundle)
            {
                Reference = AssetManager.GetAssetFromBundle<GameObject>(PropData.prefabname);
            }
            else
            {
                Reference = AssetManager.GetAssetFromGame<GameObject>(PropData.prefabname);
            }

            if (Reference)
            {
                GameObject PropObj = UnityEngine.Object.Instantiate<GameObject>(Reference, PropData.position.GetVector3Unity(), PropData.rotation.GetQuaternionUnity());
                if (PropObj)
                {
                    ObjectGuid GUIDObj = PropObj.GetComponent<ObjectGuid>();
                    if (GUIDObj == null)
                    {
                        GUIDObj = PropObj.AddComponent<ObjectGuid>();
                    }
                    PdidTable.RuntimeRegister(GUIDObj, PropData.guid);

                    if (PropData.prefabname == "cs_mansion")
                    {
                        MaterialsContainer.ApplyInGameMaterials(PropObj);
                    }

                    Container[] Containers = PropObj.GetComponentsInChildren<Container>();

                    foreach (Container Container in Containers)
                    {
                        Container.m_NotPopulated = false;
                        Container.m_Inspected = true;
                        Container.m_StartInspected = true;
                        Container.DestroyAllGear();
                        Container.m_GearToInstantiate.Clear();
                    }
                }
            }
        }

        public static void HandlePropMoved(string GUID, Vector3 NewPosition)
        {
            GameObject ExistingProp = PdidTable.GetGameObject(GUID);

            if (ExistingProp)
            {
                ExistingProp.transform.position = NewPosition;
                return;
            }
        }

        public static void HandlePropMoved(string GUID, Vector3 NewPosition, Vector3 FinalPosition, Vector3 VelocityPerSecond)
        {
            GameObject ExistingProp = PdidTable.GetGameObject(GUID);

            if (ExistingProp)
            {
                ExistingProp.transform.position = NewPosition;


                Comps.PropMovemenetPredict Predict = ExistingProp.GetComponent<Comps.PropMovemenetPredict>();

                if (Predict == null)
                {
                    Predict = ExistingProp.AddComponent<Comps.PropMovemenetPredict>();
                }
                Predict.m_Destination = FinalPosition;
                Predict.VelocityPerSecond = VelocityPerSecond;
                Predict.enabled = true;

                return;
            }
        }

        public static void HandlePropRemove(string GUID)
        {
            GameObject GearObject = PdidTable.GetGameObject(GUID);
            if (GearObject)
            {
                //FrostBound.Logger.Log(ConsoleColor.Green, $"ClientRemoveProp {GUID} found and deleted");
                UnityEngine.Object.Destroy(GearObject);
            }
            else
            {
                //FrostBound.Logger.Log(ConsoleColor.Red, $"ClientRemoveProp {GUID} not found!");
            }
        }

    }
}
