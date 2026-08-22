# Unit Tests

The project uses [TUnit](https://tunit.dev/) for unit testing and the [AwesomeAssertions](https://awesomeassertions.org/) library for assertions.

## Test Names

Test names follow the classic `MethodName_StateUnderTest_ExpectedBehavior` style that is commonly used by Microsoft and has become somewhat of an industry standard.

## Test Structure

We follow the Arrange-Act-Assert pattern in our unit tests:

1. **Arrange** inputs and targets. Arrange steps should set up the test case. Does the test require any objects or special settings? Does it need to prep a database? Does it need to log into a web app? Handle all of these operations at the start of the test.
2. **Act** on the target behavior. Act steps should cover the main thing to be tested. This could be calling a function or method, calling a REST API, or interacting with a web page. Keep actions focused on the target behavior.
3. **Assert** expected outcomes. Act steps should elicit some sort of response. Assert steps verify the goodness or badness of that response. Sometimes, assertions are as simple as checking numeric or string values. Other times, they may require checking multiple facets of a system. Assertions will ultimately determine if the test passes or fails.
