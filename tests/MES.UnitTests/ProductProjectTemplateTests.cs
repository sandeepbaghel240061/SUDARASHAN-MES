using MES.ProductProjects;

namespace MES.UnitTests;

public class ProductProjectTemplateTests
{
    [Fact]
    public void The_sample_pump_has_unique_operations_and_components_for_every_code_prefix()
    {
        var template = ProductProjectTemplates.CentrifugalPump("MY-PUMP");

        template.IsSerialized.ShouldBeTrue();
        template.SerialPattern.ShouldContain("{SEQ}");
        template.Operations.Select(operation => operation.OperationNumber).Distinct().Count().ShouldBe(template.Operations.Count);
        template.Components.ShouldAllBe(component => component.MaterialCode.StartsWith("MY-PUMP-"));
        template.Components.Select(component => component.OperationNumber)
            .ShouldAllBe(number => number == null || template.Operations.Any(operation => operation.OperationNumber == number));
    }
}
