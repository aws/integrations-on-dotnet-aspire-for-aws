// Copyright Amazon.com, Inc. or its affiliates. All Rights Reserved.

using Amazon.CDK.CloudAssemblySchema;
using Amazon.CDK.CXAPI;
using Amazon.CloudFormation;
using Amazon.JSII.Runtime.Deputy;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.AWS.CDK;
using Microsoft.Extensions.Logging;

namespace Aspire.Hosting.AWS.Provisioning;

internal sealed class CDKStackResourceProvisioner(
    ResourceLoggerService loggerService,
    ResourceNotificationService notificationService)
    : CloudFormationTemplateResourceProvisioner<StackResource>(loggerService, notificationService)
{
    protected override async Task GetOrCreateResourceAsync(StackResource resource, CancellationToken cancellationToken)
    {
        var logger = LoggerService.GetLogger(resource);
        await ProvisionCDKStackAssetsAsync(resource, logger, cancellationToken).ConfigureAwait(false);
        await base.GetOrCreateResourceAsync(resource, cancellationToken).ConfigureAwait(false);
    }

    private static async Task ProvisionCDKStackAssetsAsync(StackResource resource, ILogger logger, CancellationToken cancellationToken)
    {
        if (!resource.TryGetStackArtifact(out var artifact))
        {
            throw new AWSProvisioningException("Failed to provision stack assets. Could not retrieve stack artifact.");
        }

        var manifests = GetAssetManifests(artifact);

        await CheckAndUploadManifestsAsync(manifests, artifact.Assembly.Directory, resource.AWSSDKConfig, logger, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Returns the contents of the asset manifests that the stack depends on.
    /// </summary>
    /// <remarks>
    /// jsii creates the dependencies as their declared type <see cref="CloudArtifact"/>, so <c>OfType&lt;AssetManifestArtifact&gt;()</c> never finds one.
    /// </remarks>
    internal static List<IAssetManifest> GetAssetManifests(CloudFormationStackArtifact artifact)
        => artifact.Dependencies
            .Where(AssetManifestArtifact.IsAssetManifestArtifact)
            .Select(a => ((DeputyBase)a.Manifest.Properties!).UnsafeCast<IAssetManifestProperties>().File)
            .Select(file => Manifest.LoadAssetManifest(Path.Combine(artifact.Assembly.Directory, file)))
            .ToList();

    internal static async Task CheckAndUploadManifestsAsync(
        IEnumerable<IAssetManifest> manifests,
        string assemblyDirectory,
        IAWSSDKConfig? awsSdkConfig,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var manifestList = manifests.ToList();

        if (manifestList.Any(m => m.DockerImages?.Count > 0))
        {
            logger.LogError("Container image assets are currently not supported");
            throw new AWSProvisioningException("Failed to provision stack assets. Provisioning container image assets are currently not supported.");
        }

        var uploader = new CDKAssetUploader(awsSdkConfig, logger);
        foreach (var manifest in manifestList)
        {
            if (manifest.Files is { Count: > 0 })
            {
                await uploader.UploadFileAssetsAsync(manifest.Files, assemblyDirectory, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    protected override void HandleTemplateProvisioningException(Exception ex, StackResource resource, ILogger logger)
    {
        if (ex.InnerException is AmazonCloudFormationException inner && inner.Message.StartsWith(@"Unable to fetch parameters [/cdk-bootstrap/"))
        {
            logger.LogError("The environment doesn't have the CDK toolkit stack installed. Use 'cdk boostrap' to setup your environment for use AWS CDK with Aspire");
        }
    }
}
