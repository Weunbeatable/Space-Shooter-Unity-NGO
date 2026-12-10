using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;

namespace Assets.Scripts.Core.Abilities.Filters
{
    public class ClientIDFilter : FilterStrategy
    {
        [SerializeField]private ulong ownerClientID;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (this.gameObject.TryGetComponent<NetworkObject>(out NetworkObject networkObject))
            {
                // assign the ownerid at the start to prevent damaging self wrongly later on. 
                ownerClientID = networkObject.OwnerClientId;

            }
            
        }
        public override IEnumerable<GameObject> Filter(IEnumerable<GameObject> objectsToFilter)
        {
            foreach (GameObject gameObject in objectsToFilter)
            {
                if (gameObject.transform.parent != null && gameObject.transform.parent.TryGetComponent<ShipPlayer>(out ShipPlayer networkobj))
                {
            /*        if (networkobj.OwnerClientId == ownerClientID)
                    {
                        continue; // no need to do anything if its yourself. 
                    }*/
                    Debug.Log("filtered for " + gameObject.name);
                    yield return gameObject; // return that other object so we can do something with it. 

                }
            }
        }
    }
}
