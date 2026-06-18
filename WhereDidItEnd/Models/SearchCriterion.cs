using CommunityToolkit.Mvvm.ComponentModel;

namespace WhereDidItEnd.Models;

public partial class SearchCriterion : ObservableObject
{
    private static readonly SearchOperator[] DefaultOperators =
    [
        SearchOperator.Contains,
        SearchOperator.Equals,
        SearchOperator.StartsWith,
        SearchOperator.EndsWith,
        SearchOperator.Exists,
        SearchOperator.IsEmpty,
        SearchOperator.GreaterThan,
        SearchOperator.LessThan,
        SearchOperator.Between
    ];

    private static readonly SearchOperator[] DocumentContentsOperators =
    [
        SearchOperator.Contains,
        SearchOperator.Exists,
        SearchOperator.IsEmpty
    ];

    private SearchableField field = SearchableField.All;
    private SearchOperator operatorType = SearchOperator.Contains;
    private string value = string.Empty;
    private string secondValue = string.Empty;

    public SearchableField Field
    {
        get => this.field;
        set
        {
            if(!SetProperty(ref this.field, value)) return;

            OnPropertyChanged(nameof(AvailableOperators));

            if(!AvailableOperators.Contains(Operator))
                Operator = AvailableOperators[0];
        }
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

    public IReadOnlyList<SearchOperator> AvailableOperators =>
        Field == SearchableField.DocumentContents ? DocumentContentsOperators : DefaultOperators;

    public SearchCriterion Clone() => new()
    {
        Field       = Field,
        Operator    = Operator,
        Value       = Value,
        SecondValue = SecondValue
    };
}
