using UnityEngine;

public class Test : MonoBehaviour
{
    int[] array = { -1, -3, -4, -5,-2 };
    int largestnumber =int.MinValue;
    int secondLargestnumber = int.MinValue;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        foreach (int i in array)
        {
           
            if (i> largestnumber)
            {
                if (secondLargestnumber < largestnumber )
                    secondLargestnumber = largestnumber;
                largestnumber = i;
            }

        }
        Debug.Log("largestNumber" + largestnumber);
        Debug.Log("SecondlargestNumber" + secondLargestnumber);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
