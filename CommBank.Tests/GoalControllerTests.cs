using CommBank.Controllers;
using CommBank.Models;
using CommBank.Services;
using CommBank.Tests.Fake;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CommBank.Tests;

public class GoalControllerTests
{
    private const string ValidUserId = "64b7f0c2a1b2c3d4e5f60718";
    private const string OtherUserId = "64b7f0c2a1b2c3d4e5f60719";
    private const string MissingUserId = "64b7f0c2a1b2c3d4e5f60720";

    private readonly FakeCollections collections;

    public GoalControllerTests()
    {
        collections = new();
    }

    [Fact]
    public async Task GetAll()
    {
        // Arrange
        var goals = collections.GetGoals();
        var users = collections.GetUsers();
        IGoalsService goalsService = new FakeGoalsService(goals, goals[0]);
        IUsersService usersService = new FakeUsersService(users, users[0]);
        GoalController controller = new(goalsService, usersService);

        // Act
        var httpContext = new DefaultHttpContext();
        controller.ControllerContext.HttpContext = httpContext;
        var result = await controller.Get();

        // Assert
        Assert.Equal(goals.Count, result.Count);
        var index = 0;
        foreach (Goal goal in result)
        {
            Assert.IsAssignableFrom<Goal>(goal);
            Assert.Equal(goals[index].Id, goal.Id);
            Assert.Equal(goals[index].Name, goal.Name);
            index++;
        }
    }

    [Fact]
    public async Task Get()
    {
        // Arrange
        var goals = collections.GetGoals();
        var users = collections.GetUsers();
        IGoalsService goalsService = new FakeGoalsService(goals, goals[0]);
        IUsersService usersService = new FakeUsersService(users, users[0]);
        GoalController controller = new(goalsService, usersService);

        // Act
        var httpContext = new DefaultHttpContext();
        controller.ControllerContext.HttpContext = httpContext;
        var result = await controller.Get(goals[0].Id!);

        // Assert
        Assert.IsAssignableFrom<Goal>(result.Value);
        Assert.Equal(goals[0], result.Value);
        Assert.NotEqual(goals[1], result.Value);
    }

    [Fact]
    public async Task GetForUser_ValidUser_ReturnsOnlyThatUsersGoals()
    {
        // Arrange
        var goals = new List<Goal>
        {
            new()
            {
                Id = "64b7f0c2a1b2c3d4e5f60721",
                UserId = ValidUserId,
                Name = "House Down Payment",
                Icon = "🏠",
            },
            new()
            {
                Id = "64b7f0c2a1b2c3d4e5f60722",
                UserId = ValidUserId,
                Name = "Trip to London",
                Icon = "✈️",
            },
            new()
            {
                Id = "64b7f0c2a1b2c3d4e5f60723",
                UserId = OtherUserId,
                Name = "Tesla Model Y",
                Icon = "🚗",
            },
        };
        var service = new StubGoalsService(goals);
        var controller = CreateController(service);

        // Act
        var result = await controller.GetForUser(ValidUserId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(ValidUserId, service.RequestedUserId);
        Assert.Equal(2, result!.Count);
        Assert.All(result, goal =>
        {
            Assert.IsAssignableFrom<Goal>(goal);
            Assert.Equal(ValidUserId, goal.UserId);
        });
        Assert.Equal(
            new[] { "House Down Payment", "Trip to London" },
            result.Select(goal => goal.Name));
        Assert.Equal(
            new[] { "🏠", "✈️" },
            result.Select(goal => goal.Icon));
    }

    [Fact]
    public async Task GetForUser_UserWithNoGoals_ReturnsEmptyList()
    {
        // Arrange
        var goals = new List<Goal>
        {
            new()
            {
                Id = "64b7f0c2a1b2c3d4e5f60721",
                UserId = OtherUserId,
                Name = "Other user's goal",
            },
        };
        var service = new StubGoalsService(goals);
        var controller = CreateController(service);

        // Act
        var result = await controller.GetForUser(ValidUserId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(ValidUserId, service.RequestedUserId);
        Assert.Empty(result!);
    }

    [Fact]
    public async Task GetForUser_MissingUser_ReturnsEmptyList()
    {
        // Arrange
        var goals = new List<Goal>
        {
            new()
            {
                Id = "64b7f0c2a1b2c3d4e5f60721",
                UserId = ValidUserId,
                Name = "Existing goal",
            },
        };
        var service = new StubGoalsService(goals);
        var controller = CreateController(service);

        // Act
        var result = await controller.GetForUser(MissingUserId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(MissingUserId, service.RequestedUserId);
        Assert.Empty(result!);
    }

    [Fact]
    public async Task GetForUser_InvalidUserId_ReturnsEmptyList()
    {
        // Arrange
        var goals = new List<Goal>
        {
            new()
            {
                Id = "64b7f0c2a1b2c3d4e5f60721",
                UserId = ValidUserId,
                Name = "Existing goal",
            },
        };
        var service = new StubGoalsService(goals);
        var controller = CreateController(service);
        const string invalidUserId = "not-a-valid-user-id";

        // Act
        var result = await controller.GetForUser(invalidUserId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(invalidUserId, service.RequestedUserId);
        Assert.Empty(result!);
    }

    [Fact]
    public async Task GetForUser_ServiceReturnsNull_ReturnsNull()
    {
        // Arrange
        var service = new StubGoalsService(returnNullForUser: true);
        var controller = CreateController(service);

        // Act
        var result = await controller.GetForUser(MissingUserId);

        // Assert
        Assert.Null(result);
        Assert.Equal(MissingUserId, service.RequestedUserId);
    }

    [Fact]
    public void GetForUser_RouteRequires24CharacterUserId()
    {
        // Arrange
        var method = typeof(GoalController).GetMethod(nameof(GoalController.GetForUser));

        // Act
        var attribute = Assert.IsType<HttpGetAttribute>(
            Assert.Single(method!.GetCustomAttributes(typeof(HttpGetAttribute), false)));

        // Assert
        Assert.Equal("User/{id:length(24)}", attribute.Template);
    }

    private static GoalController CreateController(IGoalsService goalsService)
    {
        var users = new FakeCollections().GetUsers();
        IUsersService usersService = new FakeUsersService(users, users[0]);
        var controller = new GoalController(goalsService, usersService)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext(),
            },
        };

        return controller;
    }

    private sealed class StubGoalsService : IGoalsService
    {
        private readonly List<Goal> goals;
        private readonly bool returnNullForUser;

        public string? RequestedUserId { get; private set; }

        public StubGoalsService(IEnumerable<Goal>? goals = null, bool returnNullForUser = false)
        {
            this.goals = goals?.ToList() ?? new List<Goal>();
            this.returnNullForUser = returnNullForUser;
        }

        public Task<List<Goal>?> GetForUserAsync(string id)
        {
            RequestedUserId = id;

            if (returnNullForUser)
            {
                return Task.FromResult<List<Goal>?>(null);
            }

            var userGoals = goals.Where(goal => goal.UserId == id).ToList();
            return Task.FromResult<List<Goal>?>(userGoals);
        }

        public Task<List<Goal>> GetAsync() => Task.FromResult(goals.ToList());

        public Task<Goal?> GetAsync(string id) =>
            Task.FromResult(goals.FirstOrDefault(goal => goal.Id == id));

        public Task CreateAsync(Goal newGoal) => Task.CompletedTask;

        public Task UpdateAsync(string id, Goal updatedGoal) => Task.CompletedTask;

        public Task RemoveAsync(string id) => Task.CompletedTask;
    }
}
