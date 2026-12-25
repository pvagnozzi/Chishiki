---
description: 'Infrastructure as Code with Bicep'
applyTo: '**/*.bicep'
---

## Runtime boundaries

Follow the repository entry point first. Use only tools actually available in this runtime; tool names, model names, handoffs and permission declarations in examples are not runtime configuration. Do not delegate unless the user authorizes it. Never bypass approval or sandbox controls. Chishiki-specific rules take precedence over generic catalog guidance; .editorconfig controls formatting. Apply guides only to matching tasks and domains, not merely matching globs. Memory, specification, tracking, blog and legacy-framework workflows are opt-in, not requirements for routine edits. Do not create persistent lessons, memories or scratch logs without a task requirement. Provide concise decisions and verification results, not private chain-of-thought; user-requested output formats take precedence over profile defaults.

## Naming Conventions

-   When writing Bicep code, use lowerCamelCase for all names (variables, parameters, resources)
-   Use resource type descriptive symbolic names (e.g., 'storageAccount' not 'storageAccountName')
-   Avoid using 'name' in a symbolic name as it represents the resource, not the resource's name
-   Avoid distinguishing variables and parameters by the use of suffixes

## Structure and Declaration

-   Always declare parameters at the top of files with @description decorators
-   Use latest stable API versions for all resources
-   Use descriptive @description decorators for all parameters
-   Specify minimum and maximum character length for naming parameters

## Parameters

-   Set default values that are safe for test environments (use low-cost pricing tiers)
-   Use @allowed decorator sparingly to avoid blocking valid deployments
-   Use parameters for settings that change between deployments

## Variables

-   Variables automatically infer type from the resolved value
-   Use variables to contain complex expressions instead of embedding them directly in resource properties

## Resource References

-   Use symbolic names for resource references instead of reference() or resourceId() functions
-   Create resource dependencies through symbolic names (resourceA.id) not explicit dependsOn
-   For accessing properties from other resources, use the 'existing' keyword instead of passing values through outputs

## Resource Names

-   Use template expressions with uniqueString() to create meaningful and unique resource names
-   Add prefixes to uniqueString() results since some resources don't allow names starting with numbers

## Child Resources

-   Avoid excessive nesting of child resources
-   Use parent property or nesting instead of constructing resource names for child resources

## Security

-   Never include secrets or keys in outputs
-   Use resource properties directly in outputs (e.g., storageAccount.properties.primaryEndpoints)

## Documentation

-   Include helpful // comments within your Bicep files to improve readability
