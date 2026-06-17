using CommunityToolkit.Mvvm.ComponentModel;

namespace WhereDidItEnd.Models;

public partial class SearchCriterion : ObservableObject
{
    private SearchableField field = SearchableField.All;
    private SearchOperator operatorType = SearchOperator.Contains;
    private string value = string.Empty;
    private string secondValue = string.Empty;

    public SearchableField Field
    {
        get => this.field;
        set => SetProperty(ref this.field, value);
    }

    public SearchOperator Operator
    {
        get => operatorType;
        set => SetProperty(ref operatorType, value);
    }

    public string Value
    {
        get => value;
        set => SetProperty(ref this.value, value);
    }

    public string SecondValue
    {
        get => secondValue;
        set => SetProperty(ref secondValue, value);
    }

    public SearchCriterion Clone() => new()
    {
        Field       = Field,
        Operator    = Operator,
        Value       = Value,
        SecondValue = SecondValue
    };
}
