using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using System;

public abstract class TargetingStrategy : NetworkBehaviour
{
    public abstract void StartTargeting(GameObject user, Action<IEnumerable<GameObject>> finished);

}
