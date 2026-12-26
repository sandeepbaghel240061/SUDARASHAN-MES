using MES.ProcessEngine.Custom;
using MES.Shared.WebComponents;
using Shouldly;

namespace MES.UnitTests.WebComponents;

public sealed class WebComponentMarkupTests
{
    [Fact]
    public void A_valid_component_has_no_issues()
    {
        var check = WebComponentMarkup.Check("<mes-defects-3d model=\"DEMO-SAMPLE-PUMP\" order=\"PO-1\" heat-map=\"true\" height=\"600\"></mes-defects-3d>");

        check.Issues.ShouldBeEmpty();
        check.Component.ShouldNotBeNull();
        check.ValueOf("order").ShouldBe("PO-1");
        check.ValueOf("metric").ShouldBe("count");
    }

    [Fact]
    public void A_tag_that_does_not_exist_is_an_error()
    {
        var check = WebComponentMarkup.Check("<mes-unknown-thing model=\"X\">");

        check.HasErrors.ShouldBeTrue();
        check.Errors.Single().Message.ShouldContain("does not exist");
    }

    [Fact]
    public void A_tag_without_a_hyphen_is_not_a_web_component()
    {
        WebComponentMarkup.Check("<div>").HasErrors.ShouldBeTrue();
    }

    [Fact]
    public void An_unknown_attribute_is_only_a_warning()
    {
        var check = WebComponentMarkup.Check("<mes-defects-3d model=\"M\" colour=\"red\">");

        check.HasErrors.ShouldBeFalse();
        check.Issues.Single().Severity.ShouldBe(WebComponentIssueSeverity.Warning);
    }

    [Theory]
    [InlineData("<mes-defects-3d>")]
    [InlineData("<mes-defects-3d model=\"M\" mode=\"edit\">")]
    [InlineData("<mes-defects-3d model=\"M\" height=\"10\">")]
    [InlineData("<mes-defects-3d model=\"M\" height=\"abc\">")]
    [InlineData("<mes-defects-3d model=\"M\" heat-map=\"maybe\">")]
    [InlineData("<mes-defects-3d model=\"M\" link-part=\"1 bad\">")]
    [InlineData("<mes-defects-3d model=\"M\"> text after")]
    [InlineData("")]
    public void Missing_or_wrong_values_are_errors(string markup)
    {
        WebComponentMarkup.Check(markup).HasErrors.ShouldBeTrue();
    }

    [Fact]
    public void Attribute_without_value_is_true_and_output_links_are_found()
    {
        var check = WebComponentMarkup.Check("<mes-defects-3d model=\"M\" heat-map link-part=\"PartField\" link-defect-count=\"Count\"/>");

        check.HasErrors.ShouldBeFalse();
        check.ValueOf("heat-map").ShouldBe("true");
        WebComponentMarkup.OutputLinks(check).ShouldBe([("part", "PartField"), ("defect-count", "Count")]);
    }

    [Fact]
    public void Suggestions_offer_components_first_and_then_missing_attributes()
    {
        WebComponentMarkup.Suggest("<").Select(suggestion => suggestion.Label).ShouldContain("mes-defects-3d");

        var attributes = WebComponentMarkup.Suggest("<mes-defects-3d model=\"M\">").Select(suggestion => suggestion.Label).ToList();
        attributes.ShouldNotContain("model");
        attributes.ShouldContain("link-defect");
    }

    [Fact]
    public void Texts_fall_back_to_english()
    {
        WebComponentText.Get("defects3d.saveDefect", "de-DE").ShouldBe("Fehler speichern");
        WebComponentText.Get("defects3d.saveDefect", "ja").ShouldBe("Save defect");
        WebComponentText.Get("defects3d.saveDefect", null).ShouldBe("Save defect");
    }

    [Fact]
    public void Every_text_is_translated_into_every_language()
    {
        foreach (var key in WebComponentText.Keys)
        {
            var english = WebComponentText.Get(key, "en");
            foreach (var language in WebComponentText.Languages.Where(language => language != "en"))
            {
                WebComponentText.Get(key, language).ShouldNotBeNullOrWhiteSpace($"{key} / {language}");
            }
            english.ShouldNotBe(key);
        }
    }

    [Fact]
    public void A_form_with_a_component_field_is_validated()
    {
        var form = new CustomFormBody
        {
            Fields =
            [
                new CustomFormField { Name = "part", Kind = "Text" },
                new CustomFormField { Name = "view", Kind = "Component", IsRequired = true, ComponentMarkup = "<mes-defects-3d model=\"M\" link-part=\"part\">" },
            ],
        };

        CustomValidation.ValidateForm(form);

        form.Fields[1].IsRequired.ShouldBeFalse();
    }

    [Fact]
    public void A_form_with_a_broken_component_or_link_is_refused()
    {
        var brokenTag = new CustomFormBody { Fields = [new CustomFormField { Name = "view", Kind = "Component", ComponentMarkup = "<mes-nope>" }] };
        Should.Throw<MES.Domain.Common.DomainException>(() => CustomValidation.ValidateForm(brokenTag));

        var missingField = new CustomFormBody { Fields = [new CustomFormField { Name = "view", Kind = "Component", ComponentMarkup = "<mes-defects-3d model=\"M\" link-part=\"nothing\">" }] };
        Should.Throw<MES.Domain.Common.DomainException>(() => CustomValidation.ValidateForm(missingField));

        var wrongKind = new CustomFormBody
        {
            Fields =
            [
                new CustomFormField { Name = "flag", Kind = "Boolean" },
                new CustomFormField { Name = "view", Kind = "Component", ComponentMarkup = "<mes-defects-3d model=\"M\" link-part=\"flag\">" },
            ],
        };
        Should.Throw<MES.Domain.Common.DomainException>(() => CustomValidation.ValidateForm(wrongKind));
    }
}
