using Microsoft.Extensions.Options;
using SmartCitySurveillance.Models.Cameras;
using SmartCitySurveillance.Models.Options;

namespace SmartCitySurveillance.Core.Services;

public interface ICameraStreamUrlBuilderService
{
    /// <summary>
    /// Build Absolute Path for the Stream
    /// </summary>
    /// <param name="camera"></param>
    /// <returns></returns>
    string BuildAbsolute(CameraDTO camera);

    /// <summary>
    /// Build Absolute Path for the Stream Segment
    /// </summary>
    /// <param name="camera"></param>
    /// <param name="segmentName"></param>
    /// <returns></returns>
    string BuildSegmentPath(CameraDTO camera, string segmentName);
}

public class CameraStreamUrlBuilderService : ICameraStreamUrlBuilderService
{
    private readonly CameraStreamOptions _opt;

    public CameraStreamUrlBuilderService(IOptions<CameraStreamOptions> opt)
    {
        _opt = opt.Value;
    }

    public string BuildAbsolute(CameraDTO camera)
    {
        var path = $"{camera.FacilityId}/{camera.Id}/stream.m3u8";

        return $"{_opt.BaseStreamPath.TrimEnd('/')}/{path.TrimStart('/')}";
    }

    public string BuildSegmentPath(CameraDTO camera, string segmentName)
    {
        var path = $"{camera.FacilityId}/{camera.Id}/{segmentName}";

        return $"{_opt.BaseStreamPath.TrimEnd('/')}/{path.TrimStart('/')}";
    }
}
