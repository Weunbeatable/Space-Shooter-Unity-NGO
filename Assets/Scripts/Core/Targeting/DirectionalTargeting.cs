using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;


public class DirectionalTargeting : TargetingStrategy
{
    public override void StartTargeting(GameObject user, Action<IEnumerable<GameObject>> finished)
    {
        print("looking At Direction to Target");
    }
}
