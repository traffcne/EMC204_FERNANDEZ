using UnityEngine;

public class CarSelect : MonoBehaviour
{
    [SerializeField] public GameObject[] gameUI; 
    [SerializeField] public GameObject[] cars;

    public void Car1() => SelectCar(0);
    public void Car2() => SelectCar(1);
    public void Car3() => SelectCar(2);

    private void SelectCar(int selectedIndex)
    {
        gameUI[0].SetActive(false);
        gameUI[1].SetActive(true);

        for (int i = 0; i < cars.Length; i++)
        {
            if (cars[i] != null)
            {
                cars[i].SetActive(i == selectedIndex);
            }
        }
    }
}