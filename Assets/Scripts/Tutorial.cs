using UnityEngine;
using System.Collections;
using TMPro;

public class Tutorial : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI MoveText;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
       StartCoroutine(TutorialTxt());
    }

    IEnumerator TutorialTxt()
    {
        MoveText.text = "Left click and hold in the direction you wanna move";
        yield return new WaitForSeconds(5f);
        MoveText.text = "Move towards the smaller atoms to attack";
        yield return new WaitForSeconds(5f);
        MoveText.text = "";
    }
}
