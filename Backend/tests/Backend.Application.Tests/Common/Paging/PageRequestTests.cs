using AwesomeAssertions;
using Backend.Application.Common.Paging;
using Xunit;

namespace Backend.Application.Tests.Common.Paging;

public sealed class PageRequestTests
{
    [Fact]
    public void Converts_a_page_number_and_size_to_offset_and_limit()
    {
        var page = PageRequest.FromPage(pageNumber: 3, pageSize: 20);

        page.Should().Be(new PageRequest(40, 20));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(49, 1)]
    [InlineData(50, 2)]
    public void Tells_the_page_number_an_offset_falls_in(int offset, int pageNumber)
    {
        var page = new PageRequest(offset, PageRequest.DefaultLimit);

        page.PageNumber.Should().Be(pageNumber);
    }
}
