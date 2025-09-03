# TaskApplication Tests

This project contains comprehensive tests for the TaskApplication API, including unit tests, integration tests, and API testing scripts.

## Project Structure

```
TaskApplication.Tests/
├── Base/                     # Base test classes
│   └── BaseIntegrationTest.cs
├── Integration/              # Integration tests
│   ├── AuthControllerTests.cs
│   └── TasksControllerTests.cs
├── Unit/                     # Unit tests
│   ├── JwtServiceTests.cs
│   └── TaskServiceTests.cs
├── Utilities/               # Test utilities and helpers
│   ├── HttpClientExtensions.cs
│   └── TestDataBuilder.cs
├── ApiTestScript.ps1        # PowerShell API testing script
└── README.md
```

## Running Tests

### Unit Tests Only
```bash
dotnet test --filter "FullyQualifiedName~TaskApplication.Tests.Unit"
```

### Integration Tests Only
```bash
dotnet test --filter "FullyQualifiedName~TaskApplication.Tests.Integration"
```

### All Tests
```bash
dotnet test
```

### API Testing Script
Make sure the TaskApplication.Server is running, then execute:
```powershell
.\ApiTestScript.ps1
```

Or with a custom base URL:
```powershell
.\ApiTestScript.ps1 -BaseUrl "https://localhost:7154"
```

## Test Coverage

### Unit Tests (18 tests)
- **JwtServiceTests**: Tests JWT token generation, validation, and blacklisting
- **TaskServiceTests**: Tests task CRUD operations, validation, and business logic

### Integration Tests (22 tests)
- **AuthControllerTests**: End-to-end authentication flow testing
- **TasksControllerTests**: End-to-end task management testing

### API Testing Script
- Authentication endpoints (register, login, refresh, revoke)
- Task management endpoints (CRUD operations)
- API versioning validation
- Error handling scenarios
- Security testing (unauthorized access)

## Test Data

Tests use the `TestDataBuilder` utility class to generate consistent test data:
- Valid user registration data
- Task creation and update requests
- Authentication requests
- Test entities with proper relationships

## Database Setup

### Unit Tests
Unit tests use mocking and don't require a database.

### Integration Tests
Integration tests use SQL Server LocalDB with unique test databases for each test run:
- Each test class gets its own isolated database
- Databases are automatically created and cleaned up
- Test data is seeded and cleaned between tests

## Configuration

### Test Environment
Integration tests run in the "Testing" environment with:
- Reduced logging (Warning level and above)
- Test-specific database connections
- Isolated test data

### Dependencies
- NUnit 4.2.2 for test framework
- FluentAssertions 6.12.1 for readable assertions
- Moq 4.20.72 for mocking
- AutoFixture 4.18.1 for test data generation
- Microsoft.AspNetCore.Mvc.Testing for integration tests

## Best Practices

1. **Isolation**: Each test is independent and doesn't rely on other tests
2. **Cleanup**: Test data is cleaned up after each test
3. **Realistic Data**: Tests use realistic data that matches production constraints
4. **Comprehensive Coverage**: Tests cover happy paths, error cases, and edge cases
5. **Security Testing**: Includes authorization and authentication testing
6. **Performance**: Integration tests use unique databases to avoid conflicts

## Troubleshooting

### Integration Tests Failing
If integration tests fail with "server has not been started":
1. Ensure TaskApplication.Server project builds successfully
2. Check that all dependencies are properly referenced
3. Verify database connection strings in test configuration

### API Script Failing
If the PowerShell script fails:
1. Ensure TaskApplication.Server is running (`dotnet run`)
2. Check the base URL matches the running server
3. Verify PowerShell execution policy allows script execution:
   ```powershell
   Set-ExecutionPolicy -ExecutionPolicy RemoteSigned -Scope CurrentUser
   ```

### Database Issues
If database tests fail:
1. Ensure SQL Server LocalDB is installed
2. Check connection strings in test configuration
3. Verify sufficient permissions for database creation

## Contributing

When adding new tests:
1. Follow the existing naming conventions
2. Use the `TestDataBuilder` for consistent test data
3. Add appropriate cleanup in test teardown
4. Include both positive and negative test cases
5. Update this README if adding new test categories
