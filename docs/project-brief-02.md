It is now time to implement the second and arguably much more complex part of this library: _filter selectors_ and the _function extensions_.

Filter selectors come with their own expression language which has to be considered carefully since a bad implementation can cause serious security issues. See [RFC 9535 section 4](https://datatracker.ietf.org/doc/html/rfc9535#name-security-considerations). Given that, we want those new features to be _toggelable_ so that clients will have to opt-in to enable parsing of expressions with filter selectors. That configuration should be controlled with a configuration options object that can be passed to the parser's constructor, but which defaults to a global instance of that configuration so that in its simples form, the feature can be enabled with a single call.

The filter selectors expression language is fully defined can can be controlled tightly, however the function extensions by design present an extension point that the `Larcanum.JsonPath` library should expose to its clients too for custom functions.

- We focus on sections 2.3.5. and 2.4. of [RFC 9535](https://datatracker.ietf.org/doc/html/rfc9535)
- Unit tests for filter selectors should be implemented in separate test classes to avoid cluttering the existing tests
- These changes should not change any of the existing public API surfaces of `Larcanum.JsonPath`
