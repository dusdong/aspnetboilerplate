using System;
using Shouldly;
using Xunit;

namespace Abp.BlobStoring.FileSystem.Tests.Abp.BlobStoring.FileSystem;

public class DefaultFileSystemBlobNamingNormalizerProvider_Tests : AbpBlobStoringFileSystemTestBase
{
    private readonly IBlobNamingNormalizer _blobNamingNormalizer;

    public DefaultFileSystemBlobNamingNormalizerProvider_Tests()
    {
        _blobNamingNormalizer = Resolve<IBlobNamingNormalizer>();
    }

    [Fact]
    public void NormalizeContainerName()
    {
        var input = "thisismy:*?\"<>|foldername";
        var filename = _blobNamingNormalizer.NormalizeContainerName(input);
        filename.ShouldBe(OperatingSystem.IsWindows() ? "thisismyfoldername" : input);
    }

    [Fact]
    public void NormalizeBlobName()
    {
        var input = "thisismy:*?\"<>|filename";
        var filename = _blobNamingNormalizer.NormalizeBlobName(input);
        filename.ShouldBe(OperatingSystem.IsWindows() ? "thisismyfilename" : input);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("\\")]
    public void NormalizeContainerName_With_Directory(string delimiter)
    {
        var input = $"thisis{delimiter}my:*?\"<>|{delimiter}foldername";
        var filename = _blobNamingNormalizer.NormalizeContainerName(input);
        filename.ShouldBe(OperatingSystem.IsWindows() ? $"thisis{delimiter}my{delimiter}foldername" : input);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("\\")]
    public void NormalizeBlobName_With_Directory(string delimiter)
    {
        var input = $"thisis{delimiter}my:*?\"<>|{delimiter}filename";
        var filename = _blobNamingNormalizer.NormalizeBlobName(input);
        filename.ShouldBe(OperatingSystem.IsWindows() ? $"thisis{delimiter}my{delimiter}filename" : input);
    }
}
