using IntegrityGuard.Application.Models;
using IntegrityGuard.Domain.Entities;

namespace IntegrityGuard.Application.Interfaces;

public interface IBaselineManifestBuilder
{
    BaselineManifest CreateManifest(Baseline baseline, IEnumerable<BaselineFile> files);
    string SerializeManifest(BaselineManifest manifest);
    string ComputeManifestHash(string manifestJson);
    Task WriteManifestAsync(string manifestPath, BaselineManifest manifest, CancellationToken cancellationToken = default);
}
