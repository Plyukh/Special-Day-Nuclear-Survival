using UnityEngine;
using System.Collections;

public enum RoomType
{
    Metal,
    Grass,
    Wood,
    Rock,
    Dirty
}

public class Room : MonoBehaviour
{
    [SerializeField] private MeshRenderer mesh;
    public RoomType roomType;
    public bool find;
    public bool light;
    public bool radiactive;

    public int quest = -1;
    public int questPart = -1;

    public CubeObject CubeObject
    {
        get
        {
            return mesh.GetComponent<CubeObject>();
        }
    }

    public bool Mesh()
    {
        if(mesh != null)
        {
            return true;
        }
        else
        {
            return false;
        }
    }

    private void Update()
    {
        if (find)
        {
            Find();
        }
    }

    public void Find()
    {
        if (mesh == null)
            return;
        if (mesh.GetComponent<CubeObject>() != null)
            return;

        mesh.material.color -= new Color32(0, 0, 0, 2);
    }

    public void MeshDisabled()
    {
        CubeObject cube = mesh.GetComponent<CubeObject>();
        if (cube != null)
            cube.SuppressOutline();

        mesh.GetComponent<Outline>().enabled = false;
        mesh.GetComponent<Collider>().enabled = false;
    }
}
