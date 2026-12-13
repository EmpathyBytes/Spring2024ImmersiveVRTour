using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Achievement1 : MonoBehaviour
{
    private string achievement;
    private int roomsExplored;
    public int roomsTotal;
    public bool[] roomExplored;
    public GameObject gameObject;
    public TMP_Text text;
    public GameObject toggle;

    //public string test;

    void Awake()
    {
        roomsTotal = 4;
        roomExplored = new bool[roomsTotal];
    }

    public void UpdateAchievementText()
    {
        GameObjectUtils.FindGameObjectIfNull(ref toggle, "toggle1");
        GameObjectUtils.FindGameObjectIfNull(ref gameObject, "achievement1");
        //test = "test";
        if (gameObject != null)
        {
            GameObjectUtils.GetComponentIfNull(gameObject, ref text);

            roomsExplored = 0;
            for (int i = 0; i < roomsTotal; i++)
            {
                if (roomExplored[i] == true)
                {
                    roomsExplored++;
                }
            }
            achievement = "Explore each room: " + roomsExplored + " / " + roomsTotal;
            text.text = achievement;
            if (roomsExplored == roomsTotal)
            {
                if (toggle != null)
                {
                    toggle.GetComponent<Toggle>().isOn = true;
                }
            }
        }
    }

    public void incrementAchievement(int roomNum)
    {
        if (roomNum >= 0)
        {
            roomExplored[roomNum] = true;
        }
    }
}
