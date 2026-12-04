using System.Reflection;
using Google.Protobuf.Reflection;

namespace Livekit.Server.Sdk.Dotnet.Test
{
    // generate_proto.sh compiles exposure/options.proto, whose generated classes would collide
    // with those of logger/options.proto, in a namespace of its own. These tests check that every
    // generated file descriptor still loads with the dependencies its proto declares (a wrong one
    // throws a TypeInitializationException from the first message of that file) and that the
    // options of both files are read from the right extension.
    public class GeneratedProtoDescriptorsTest
    {
        public static TheoryData<string> ReflectionClasses()
        {
            var data = new TheoryData<string>();
            foreach (var type in ReflectionTypes())
            {
                data.Add(type.FullName!);
            }
            return data;
        }

        private static IEnumerable<Type> ReflectionTypes() =>
            typeof(Room)
                .Assembly.GetTypes()
                .Where(t =>
                    t.IsPublic
                    && t.IsAbstract
                    && t.IsSealed
                    && t.Name.EndsWith("Reflection", StringComparison.Ordinal)
                    && t.GetProperty(
                        "Descriptor",
                        BindingFlags.Public | BindingFlags.Static
                    )?.PropertyType == typeof(FileDescriptor)
                );

        [Fact]
        [Trait("Category", "Unit")]
        public void BothOptionsFiles_AreGenerated()
        {
            var files = ReflectionTypes().Select(Load).Select(f => f.Name).ToList();
            Assert.Contains("logger/options.proto", files);
            Assert.Contains("exposure/options.proto", files);
        }

        [Theory]
        [Trait("Category", "Unit")]
        [MemberData(nameof(ReflectionClasses))]
        public void FileDescriptor_LoadsWithTheDependenciesOfItsProto(string reflectionClass)
        {
            var file = Load(typeof(Room).Assembly.GetType(reflectionClass)!);
            var declared = file.ToProto().Dependency;
            Assert.Equal(declared, file.Dependencies.Select(d => d.Name));
        }

        [Fact]
        [Trait("Category", "Unit")]
        public void FieldOptions_OfBothFiles_AreRead()
        {
            var secret = S3Upload.Descriptor.FindFieldByName("secret").GetOptions();
            Assert.Equal(
                Exposure.Hide.AgentTools,
                secret.GetExtension(Exposure.OptionsExtensions.Hide)
            );
            Assert.Equal(Sensitivity.Secret, secret.GetExtension(OptionsExtensions.Sensitivity));

            // Logged as PII but not hidden from any surface
            var roleArn = S3Upload.Descriptor.FindFieldByName("assume_role_arn").GetOptions();
            Assert.Equal(Sensitivity.Pii, roleArn.GetExtension(OptionsExtensions.Sensitivity));
            Assert.False(roleArn.HasExtension(Exposure.OptionsExtensions.Hide));
        }

        private static FileDescriptor Load(Type reflectionType) =>
            (FileDescriptor)
                reflectionType
                    .GetProperty("Descriptor", BindingFlags.Public | BindingFlags.Static)!
                    .GetValue(null)!;
    }
}
