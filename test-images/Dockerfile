# Never built. The container images that the integration tests of LivekitApi.Tests and
# LivekitRtc.Tests start, one stage per image: TestImages.cs reads them by stage name and
# Dependabot (docker entry in .github/dependabot.yml) bumps the tags. Pin a version tag, never
# latest: TestImagesTest checks it.
#
# livekit-server is the server of the RTC tests (RtcTestFixture.cs, ReliabilityServerFixture.cs).
# Dependabot bumps it in a pull request of its own, outside the livekit group, so that a server
# release that breaks a test fails only that pull request. The API tests run
# livekit/livekit-server:master instead, a branch, because they follow features that
# livekit/protocol releases before a server release ships them (ServiceClientFixture.cs).
FROM livekit/livekit-server:v1.14.0 AS livekit-server
FROM livekit/egress:v1.15.0 AS egress
FROM livekit/ingress:v1.6.0 AS ingress
FROM livekit/sip:v1.27.0 AS sip
FROM livekit/livekit-cli:v2.20.2 AS livekit-cli
FROM redis:8.12.0 AS redis
FROM nginx:1.31.10-alpine AS nginx
# The browser version tag (its grid is 4.54.0): Selenium.WebDriver in Directory.Packages.props
# talks to that grid
FROM selenium/standalone-chrome:158.0 AS chrome
