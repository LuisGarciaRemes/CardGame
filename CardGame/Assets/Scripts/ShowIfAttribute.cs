using UnityEngine;

public class ShowIfAttribute : PropertyAttribute
{
    public string ConditionFieldName;
    public object ExpectedValue;
    public bool HasExpectedValue;

    // Constructor for booleans
    public ShowIfAttribute(string conditionFieldName)
    {
        ConditionFieldName = conditionFieldName;
        HasExpectedValue = false;
    }

    // Constructor for enums (or specific values)
    public ShowIfAttribute(string conditionFieldName, object expectedValue)
    {
        ConditionFieldName = conditionFieldName;
        ExpectedValue = expectedValue;
        HasExpectedValue = true;
    }
}