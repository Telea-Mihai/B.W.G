using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//Recoil made using Gilbert tutorial on recoil
public class Recoil : MonoBehaviour
{
    public float RecoilX;
    public float RecoilY;
    public float RecoilZ;

    public float Snapiness;
    public float ReturnSpeed;

    public bool kickbackActive;

    public float kickbackF;
    public float kickbackSnap;
    private Vector3 curentrotation;
    public Vector3 targetrotation;
    private Vector3 kickback;
    private Vector3 defaultPos;
    private Vector3 currentPos;

    private void Update()
    {
        targetrotation = Vector3.Lerp(targetrotation, Vector3.zero, ReturnSpeed * Time.deltaTime);
        curentrotation = Vector3.Slerp(curentrotation, targetrotation, Snapiness * Time.deltaTime);
        

        currentPos = Vector3.Lerp(currentPos, kickback, kickbackF*Time.deltaTime);
        if(kickbackActive)
        transform.localPosition = currentPos;
        transform.localRotation = Quaternion.Euler(curentrotation);
        kickback = Vector3.zero;
    }

    public void RecoilFire()
    {
        targetrotation += new Vector3(RecoilX, Random.Range(-RecoilY, RecoilY), Random.Range(-RecoilZ, RecoilZ));
        kickback = Vector3.Lerp(defaultPos, transform.localPosition - Vector3.forward * Random.Range(0,kickbackF), ReturnSpeed * Time.deltaTime);
    }

    
}
