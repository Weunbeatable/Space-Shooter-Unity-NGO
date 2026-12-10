using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public abstract class EffectStrategy : NetworkBehaviour
{
    public abstract void StartEffect(GameObject user, IEnumerable<GameObject> targets, Action Finished);

}
