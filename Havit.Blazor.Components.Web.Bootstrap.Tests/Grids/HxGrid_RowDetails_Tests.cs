using Microsoft.AspNetCore.Components;

namespace Havit.Blazor.Components.Web.Bootstrap.Tests.Grids;

public class HxGrid_RowDetails_Tests : BunitTestBase
{
	private record TestItem(int Id, string Name);

	[Theory]
	[InlineData(false, "table", "div")]
	[InlineData(true, "div", "table")]
	public void HxGrid_PaginationPosition_DoesNotAddExpansionControls(bool paginationAtTop, string firstTag, string secondTag)
	{
		RenderFragment markPagination = builder =>
		{
			builder.OpenElement(0, "div");
			builder.AddAttribute(1, "class", "grid-test-pagination");
			builder.CloseElement();
		};
		var cut = Render<HxGrid<TestItem>>(parameters => parameters
			.Add(p => p.DataProvider, request => Task.FromResult(request.ApplyTo(new[] { new TestItem(1, "First") })))
			.Add(p => p.PaginationAtTop, paginationAtTop)
			.Add(p => p.PaginationTemplate, _ => markPagination)
			.Add<HxGridColumn<TestItem>>(p => p.Columns, column => column.Add(c => c.ItemTextSelector, item => item.Name)));

		var ordered = cut.FindAll("table, .grid-test-pagination");
		Assert.Equal(firstTag, ordered[0].LocalName);
		Assert.Equal(secondTag, ordered[1].LocalName);
		Assert.Empty(cut.FindAll(".hx-grid-expansion-toggle, .hx-grid-detail-row"));
	}

	[Fact]
	public void HxGrid_RowDetails_ToggleOnlyOneRowAndReportItsKey()
	{
		var changes = new List<object>();
		var cut = Render<HxGrid<TestItem>>(parameters => parameters
			.Add(p => p.DataProvider, request => Task.FromResult(request.ApplyTo(new[] { new TestItem(1, "First"), new TestItem(2, "Second") })))
			.Add(p => p.ItemKeySelector, item => item.Id)
			.Add(p => p.RowDetailTemplate, DetailTemplate)
			.Add(p => p.ExpandedKeyChanged, changes.Add)
			.Add<HxGridColumn<TestItem>>(p => p.Columns, column => column.Add(c => c.ItemTextSelector, item => item.Name)));

		var firstToggle = cut.Find("tbody tr:first-child button.hx-grid-expansion-toggle");
		Assert.Null(cut.Find("tbody tr:first-child").GetAttribute("role"));
		Assert.Equal("button", firstToggle.GetAttribute("type"));
		Assert.Equal("false", firstToggle.GetAttribute("aria-expanded"));
		firstToggle.Click();
		Assert.Equal("true", cut.Find("tbody tr:first-child button.hx-grid-expansion-toggle").GetAttribute("aria-expanded"));
		Assert.Equal("2", cut.Find(".hx-grid-detail-row td").GetAttribute("colspan"));
		Assert.Equal("Detail for First", cut.Find(".hx-grid-detail-row").TextContent.Trim());

		cut.FindAll("button.hx-grid-expansion-toggle")[1].Click();
		Assert.Equal("Detail for Second", cut.Find(".hx-grid-detail-row").TextContent.Trim());
		Assert.Null(cut.Instance.SelectedDataItem);

		cut.FindAll("button.hx-grid-expansion-toggle")[1].Click();
		Assert.Empty(cut.FindAll(".hx-grid-detail-row"));
		Assert.Equal(new object[] { 1, 2, null }, changes);
	}

	[Fact]
	public async Task HxGrid_RowDetails_ProgrammaticKeySurvivesFreshItemsAndCanBeCleared()
	{
		var item = new TestItem(1, "Original");
		var cut = Render<HxGrid<TestItem>>(parameters => parameters
			.Add(p => p.DataProvider, request => Task.FromResult(request.ApplyTo(new[] { item })))
			.Add(p => p.ItemKeySelector, row => row.Id)
			.Add(p => p.RowDetailTemplate, DetailTemplate)
			.Add(p => p.ExpandedKey, 1)
			.Add<HxGridColumn<TestItem>>(p => p.Columns, column => column.Add(c => c.ItemTextSelector, row => row.Name)));

		Assert.Equal("Detail for Original", cut.Find(".hx-grid-detail-row").TextContent.Trim());

		item = new TestItem(1, "Refreshed");
		await cut.InvokeAsync(cut.Instance.RefreshDataAsync);
		Assert.Equal("Detail for Refreshed", cut.Find(".hx-grid-detail-row").TextContent.Trim());

		cut.Render(parameters => parameters.Add(p => p.ExpandedKey, (object)null));
		Assert.Empty(cut.FindAll(".hx-grid-detail-row"));
	}

	private static RenderFragment DetailTemplate(TestItem item) => builder => builder.AddContent(0, $"Detail for {item.Name}");
}
