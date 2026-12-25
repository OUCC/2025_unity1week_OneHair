using UnityEngine;

public class SaveDifficulty : MonoBehaviour
{

	public void Save(int dif)
	{
		PlayerPrefs.SetInt("Difficulty", dif);
		RunSummary.SetDifficulty(dif);
		PlayerPrefs.Save();
	}
}

