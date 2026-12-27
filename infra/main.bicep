@description('Base name prefix for all Azure resources')
param appName string = 'expensewallet'

@description('Azure region for deployment')
param location string = resourceGroup().location

@secure()
@description('SQL Server administrator password')
param sqlAdminPassword string

@secure()
@description('JWT signing secret (min 32 characters)')
param jwtSecret string

@description('Container image for ExpenseWallet.Api (e.g. myacr.azurecr.io/expensewallet-api:latest)')
param apiImage string = 'mcr.microsoft.com/azuredocs/containerapps-helloworld:latest'

var uniqueSuffix = uniqueString(resourceGroup().id)
var storageName = toLower('${appName}${uniqueSuffix}')
var sqlServerName = '${appName}-sql-${uniqueSuffix}'
var sqlDbName = 'ExpenseWalletDb'
var serviceBusName = '${appName}-sb-${uniqueSuffix}'
var redisName = '${appName}-redis-${uniqueSuffix}'
var logAnalyticsName = '${appName}-law-${uniqueSuffix}'
var appInsightsName = '${appName}-ai-${uniqueSuffix}'
var keyVaultName = '${appName}-kv-${take(uniqueSuffix, 6)}'
var containerAppEnvName = '${appName}-env-${uniqueSuffix}'
var apiAppName = '${appName}-api'

// 1. Log Analytics + Application Insights
resource logAnalytics 'Microsoft.OperationalInsights/workspaces@2022-10-01' = {
  name: logAnalyticsName
  location: location
  properties: {
    sku: {
      name: 'PerGB2018'
    }
    retentionInDays: 30
  }
}

resource appInsights 'Microsoft.Insights/components@2020-02-02' = {
  name: appInsightsName
  location: location
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logAnalytics.id
  }
}

// 2. Azure Storage Account + receipts container
resource storage 'Microsoft.Storage/storageAccounts@2023-01-01' = {
  name: take(storageName, 24)
  location: location
  sku: {
    name: 'Standard_LRS'
  }
  kind: 'StorageV2'
  properties: {
    allowBlobPublicAccess: false
    minimumTlsVersion: 'TLS1_2'
  }
}

resource blobService 'Microsoft.Storage/storageAccounts/blobServices@2023-01-01' = {
  parent: storage
  name: 'default'
}

resource receiptsContainer 'Microsoft.Storage/storageAccounts/blobServices/containers@2023-01-01' = {
  parent: blobService
  name: 'receipts'
  properties: {
    publicAccess: 'None'
  }
}

// 3. Azure SQL Server + Database
resource sqlServer 'Microsoft.Sql/servers@2023-05-01-preview' = {
  name: sqlServerName
  location: location
  properties: {
    administratorLogin: 'sqladmin'
    administratorLoginPassword: sqlAdminPassword
    minimalTlsVersion: '1.2'
  }
}

resource sqlFirewallAllowAzure 'Microsoft.Sql/servers/firewallRules@2023-05-01-preview' = {
  parent: sqlServer
  name: 'AllowAllWindowsAzureIps'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

resource sqlDb 'Microsoft.Sql/servers/databases@2023-05-01-preview' = {
  parent: sqlServer
  name: sqlDbName
  location: location
  sku: {
    name: 'Basic'
    tier: 'Basic'
    capacity: 5
  }
}

// 4. Azure Service Bus + expense-reviewed queue
resource serviceBus 'Microsoft.ServiceBus/namespaces@2022-10-01-preview' = {
  name: serviceBusName
  location: location
  sku: {
    name: 'Basic'
    tier: 'Basic'
  }
}

resource expenseReviewedQueue 'Microsoft.ServiceBus/namespaces/queues@2022-10-01-preview' = {
  parent: serviceBus
  name: 'expense-reviewed'
}

// 5. Azure Managed Redis (replaces retiring Azure Cache for Redis)
resource redis 'Microsoft.Cache/redisEnterprise@2025-04-01' = {
  name: redisName
  location: location
  sku: {
    name: 'Balanced_B0'
  }
  properties: {
    highAvailability: 'Enabled'
    minimumTlsVersion: '1.2'
  }
}

resource redisDb 'Microsoft.Cache/redisEnterprise/databases@2025-04-01' = {
  parent: redis
  name: 'default'
  properties: {
    clientProtocol: 'Encrypted'
    evictionPolicy: 'VolatileLRU'
    clusteringPolicy: 'OSSCluster'
    port: 10000
  }
}

// 6. Azure Key Vault
resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: keyVaultName
  location: location
  properties: {
    sku: {
      family: 'A'
      name: 'standard'
    }
    tenantId: subscription().tenantId
    enableRbacAuthorization: true
  }
}

// 7. Container Apps Environment + API Container App
resource containerEnv 'Microsoft.App/managedEnvironments@2023-05-01' = {
  name: containerAppEnvName
  location: location
  properties: {
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: logAnalytics.properties.customerId
        sharedKey: logAnalytics.listKeys().primarySharedKey
      }
    }
  }
}

var storageKey = storage.listKeys().keys[0].value
var storageConnectionString = 'DefaultEndpointsProtocol=https;AccountName=${storage.name};AccountKey=${storageKey};EndpointSuffix=${environment().suffixes.storage}'
var redisKey = redisDb.listKeys().primaryKey
var redisConnectionString = '${redis.properties.hostName}:10000,password=${redisKey},ssl=True,abortConnect=False'
var serviceBusAuthRuleId = resourceId('Microsoft.ServiceBus/namespaces/AuthorizationRules', serviceBus.name, 'RootManageSharedAccessKey')
var serviceBusConnectionString = listKeys(serviceBusAuthRuleId, '2022-10-01-preview').primaryConnectionString
var sqlConnectionString = 'Server=tcp:${sqlServer.properties.fullyQualifiedDomainName},1433;Initial Catalog=${sqlDb.name};Persist Security Info=False;User ID=sqladmin;Password=${sqlAdminPassword};MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;'

resource apiApp 'Microsoft.App/containerApps@2023-05-01' = {
  name: apiAppName
  location: location
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    managedEnvironmentId: containerEnv.id
    configuration: {
      ingress: {
        external: true
        targetPort: 8080
      }
      secrets: [
        { name: 'sql-conn', value: sqlConnectionString }
        { name: 'redis-conn', value: redisConnectionString }
        { name: 'storage-conn', value: storageConnectionString }
        { name: 'sb-conn', value: serviceBusConnectionString }
        { name: 'jwt-secret', value: jwtSecret }
        { name: 'ai-conn', value: appInsights.properties.ConnectionString }
      ]
    }
    template: {
      containers: [
        {
          name: 'api'
          image: apiImage
          env: [
            { name: 'ASPNETCORE_ENVIRONMENT', value: 'Production' }
            { name: 'ConnectionStrings__DefaultConnection', secretRef: 'sql-conn' }
            { name: 'ConnectionStrings__Redis', secretRef: 'redis-conn' }
            { name: 'Storage__Provider', value: 'AzureBlob' }
            { name: 'Storage__ContainerName', value: 'receipts' }
            { name: 'Storage__AzureBlobConnectionString', secretRef: 'storage-conn' }
            { name: 'ServiceBus__ConnectionString', secretRef: 'sb-conn' }
            { name: 'JwtSettings__Secret', secretRef: 'jwt-secret' }
            { name: 'JwtSettings__Issuer', value: 'ExpenseWallet.Api' }
            { name: 'JwtSettings__Audience', value: 'ExpenseWallet.Client' }
            { name: 'JwtSettings__ExpiryMinutes', value: '60' }
            { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', secretRef: 'ai-conn' }
          ]
          resources: {
            cpu: json('0.5')
            memory: '1Gi'
          }
        }
      ]
      scale: {
        minReplicas: 0
        maxReplicas: 3
      }
    }
  }
}

output apiUrl string = 'https://${apiApp.properties.configuration.ingress.fqdn}'
output keyVaultName string = keyVault.name
output appInsightsName string = appInsights.name
output serviceBusNamespace string = serviceBus.name
output storageAccountName string = storage.name