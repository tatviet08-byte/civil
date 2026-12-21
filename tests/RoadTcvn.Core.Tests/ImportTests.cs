using System.IO;
using RoadTcvn.Core.Import;
using Xunit;

namespace RoadTcvn.Core.Tests;

public class ImportTests
{
    [Fact]
    public void Profile_reads_chainage_with_header_and_tabs()
    {
        var text = "TenCoc\tLyTrinh\tCaoDo\nH0\tKm0+000\t12.50\nC1\tKm0+025.5\t12,75\nH1\tKm0+100\t13.10\n";
        var stations = new ProfileTextReader().Read(new StringReader(text));
        Assert.Equal(3, stations.Count);
        Assert.Equal(25.5, stations[1].Chainage, 6);
        Assert.Equal(12.75, stations[1].GroundElevation, 6);
    }

    [Fact]
    public void Profile_accumulates_incremental_distances()
    {
        var text = "H0;0;10\nC1;20;10.5\nH1;30;11\n";
        var reader = new ProfileTextReader { Mode = ProfileTextReader.DistanceMode.Incremental, StartChainage = 1000 };
        var stations = reader.Read(new StringReader(text));
        Assert.Equal(new[] { 1000.0, 1020.0, 1050.0 }, new[] { stations[0].Chainage, stations[1].Chainage, stations[2].Chainage });
    }

    [Fact]
    public void Profile_rejects_decreasing_chainage()
    {
        var text = "H0;100;10\nC1;50;10\n";
        Assert.Throws<ImportException>(() => new ProfileTextReader().Read(new StringReader(text)));
    }

    [Fact]
    public void CrossSection_reads_pairs_sorted_by_offset()
    {
        var text = "Coc;LyTrinh;kc;z\nH1;Km0+100;5;10.2;-5;10.8;0;10.5\n";
        var sections = new CrossSectionTextReader().Read(new StringReader(text));
        Assert.Single(sections);
        Assert.Equal(-5, sections[0].Points[0].Offset);
        Assert.Equal(3, sections[0].Points.Count);
    }
}
