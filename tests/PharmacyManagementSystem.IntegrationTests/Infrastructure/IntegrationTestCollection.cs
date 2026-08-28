namespace PharmacyManagementSystem.IntegrationTests.Infrastructure;

[CollectionDefinition("Integration")]
public sealed class IntegrationTestCollection :
    ICollectionFixture<PharmacyWebApplicationFactory>,
    ICollectionFixture<PharmacyMvcWebApplicationFactory>;
