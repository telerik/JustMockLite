/*
 JustMock Lite
 Copyright © 2010-2015,2026 Progress Software Corporation

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

   http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
*/
using System;
using System.Collections.Generic;
using System.Linq;
using Telerik.JustMock.Core;
using Telerik.JustMock.Helpers;


#region JustMock Test Attributes
#if NUNIT
using NUnit.Framework;
using TestCategory = NUnit.Framework.CategoryAttribute;
using TestClass = NUnit.Framework.TestFixtureAttribute;
using TestMethod = NUnit.Framework.TestAttribute;
using TestInitialize = NUnit.Framework.SetUpAttribute;
using TestCleanup = NUnit.Framework.TearDownAttribute;
using AssertionException = NUnit.Framework.AssertionException;
#elif XUNIT
using Xunit;
using Telerik.JustMock.XUnit.Test.Attributes;
using TestCategory = Telerik.JustMock.XUnit.Test.Attributes.XUnitCategoryAttribute;
using TestClass = Telerik.JustMock.XUnit.Test.Attributes.EmptyTestClassAttribute;
using TestMethod = Xunit.FactAttribute;
using TestInitialize = Telerik.JustMock.XUnit.Test.Attributes.EmptyTestInitializeAttribute;
using TestCleanup = Telerik.JustMock.XUnit.Test.Attributes.EmptyTestCleanupAttribute;
using AssertionException = Telerik.JustMock.XUnit.AssertFailedException;
#elif VSTEST_PORTABLE
using Microsoft.VisualStudio.TestPlatform.UnitTestFramework;
using AssertionException = Microsoft.VisualStudio.TestPlatform.UnitTestFramework.AssertFailedException;
#else
using Microsoft.VisualStudio.TestTools.UnitTesting;
using AssertionException = Microsoft.VisualStudio.TestTools.UnitTesting.AssertFailedException;
#endif
#endregion


namespace Telerik.JustMock.Tests
{
    [TestClass]
    public class ReturnsFixture
    {
        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldReturnAValue()
        {
            var target = Mock.Create<ICloneable>();

            var clone = new object();

            Mock.Arrange(() => target.Clone()).Returns(clone);

            Assert.Equal(clone, target.Clone());
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldReturnNamedTupleFromAnonymousConstant()
        {
            var mock = Mock.Create<INamedTupleReturns>();
            var expectedAnswer = new { code = 42, desc = "Answer" };
            var expectation = Mock.Arrange(() => mock.GetAnswer(Arg.AnyString));

            Assert.Same(expectation, expectation.Returns(expectedAnswer));

            var first = mock.GetAnswer("q1");
            var second = mock.GetAnswer("q2");
            Assert.Equal(42, first.code);
            Assert.Equal("Answer", first.desc);
            Assert.Equal(42, second.code);
            Assert.Equal("Answer", second.desc);
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldReturnNamedTupleFromAnonymousConstantWithFluentArrange()
        {
            var mock = Mock.Create<INamedTupleReturns>();

            mock.Arrange(m => m.GetAnswer("q")).Returns(new { desc = "Answer", code = 42 });

            Assert.Equal((42, "Answer"), mock.GetAnswer("q"));
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldUseDeclaredTupleOrderForAnonymousConstant()
        {
            var mock = Mock.Create<INamedTupleReturns>();
            object expected = new { second = 2, first = 1 };

            Mock.Arrange(() => mock.GetPair()).Returns(expected);
            Mock.Arrange(() => mock.GetSeven()).Returns(new { g = 7, f = 6, e = 5, d = 4, c = 3, b = 2, a = 1 });

            Assert.Equal((1, 2), mock.GetPair());
            Assert.Equal((1, 2, 3, 4, 5, 6, 7), mock.GetSeven());
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldReturnNamedTupleFromAnonymousConstantAfterDoInstead()
        {
            var mock = Mock.Create<INamedTupleReturns>();
            var calls = 0;

            Mock.Arrange(() => mock.GetPair())
                .DoInstead(() => calls++)
                .Returns(new { first = 1, second = 2 });

            Assert.Equal((1, 2), mock.GetPair());
            Assert.Equal(1, calls);
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldReturnNamedTupleFromAnonymousConstantWithIgnoreInstance()
        {
            var first = Mock.Create<INamedTupleReturns>();
            var second = Mock.Create<INamedTupleReturns>();

            Mock.Arrange(() => first.GetPair())
                .IgnoreInstance()
                .Returns(new { first = 1, second = 2 });

            Assert.Equal((1, 2), first.GetPair());
            Assert.Equal((1, 2), second.GetPair());
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldPreserveNullableTupleElementValues()
        {
            var withNulls = Mock.Create<INamedTupleReturns>();
            var withValues = Mock.Create<INamedTupleReturns>();
            Mock.Arrange(() => withNulls.GetNullableElements()).Returns(new { code = (int?)null, desc = (string)null });
            Mock.Arrange(() => withValues.GetNullableElements()).Returns(new { code = (int?)42, desc = "Answer" });

            var nulls = withNulls.GetNullableElements();
            Assert.Null(nulls.code);
            Assert.Null(nulls.desc);

            var values = withValues.GetNullableElements();
            Assert.Equal((int?)42, values.code);
            Assert.Equal("Answer", values.desc);
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldRejectAnonymousConstantWithMismatchedShape()
        {
            AssertNamedAnswerShapeError(new { desc = "fixture-payload-213" }, "missing property 'code'");
            AssertNamedAnswerShapeError(new { code = 42, desc = "fixture-payload-213", extra = true }, "unexpected property 'extra'");
            AssertNamedAnswerShapeError(new { Code = 42, desc = "fixture-payload-213" }, "found 'Code'; names are case-sensitive");
            AssertNamedAnswerShapeError(new { code = 42L, desc = "fixture-payload-213" },
                "property 'code' has type 'System.Int64'; expected 'System.Int32'");
        }

        private static void AssertNamedAnswerShapeError<T>(T value, string expectedDetail)
        {
            var mock = Mock.Create<INamedTupleReturns>(Behavior.Strict);
            var expectation = Mock.Arrange(() => mock.GetAnswer(Arg.AnyString));

            var message = Assert.Throws<MockException>(() => expectation.Returns(value)).Message;
            Assert.True(message.Contains("Expected tuple (System.Int32 code, System.String desc)"));
            Assert.True(message.Contains(expectedDetail));
            Assert.False(message.Contains("fixture-payload-213"));
            Assert.Throws<StrictMockException>(() => mock.GetAnswer("q"));
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldRejectAnonymousConstantForUnsupportedTupleSignatures()
        {
            var mock = Mock.Create<INamedTupleReturns>();
            var answer = new { code = 42, desc = "Answer" };

            AssertLegacyReturnMismatch(() => Mock.Arrange(() => mock.GetUnnamed()).Returns(answer));
            AssertLegacyReturnMismatch(() => Mock.Arrange(() => mock.GetPartiallyNamed()).Returns(answer));
            AssertLegacyReturnMismatch(() => Mock.Arrange(() => mock.GetNullableTuple()).Returns(answer));
            AssertLegacyReturnMismatch(() => Mock.Arrange(() => mock.GetReferenceTuple()).Returns(answer));
            AssertLegacyReturnMismatch(() => Mock.Arrange(() => mock.GetNested())
                .Returns(new { code = 42, values = (a: 1, b: 2) }));
            AssertLegacyReturnMismatch(() => Mock.Arrange(() => mock.GetWrappedNested())
                .Returns(new { code = 42, values = new[] { (a: 1, b: 2) } }));
            AssertLegacyReturnMismatch(() => Mock.Arrange(() => mock.GetEight())
                .Returns(new { a = 1, b = 2, c = 3, d = 4, e = 5, f = 6, g = 7, h = 8 }));
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldRejectNamedClassForNamedTuple()
        {
            var mock = Mock.Create<INamedTupleReturns>();

            AssertLegacyReturnMismatch(() => Mock.Arrange(() => mock.GetAnswer("q")).Returns(new NamedAnswer()));
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldRejectAnonymousConstantOutsideFirstInterfaceReturn()
        {
            var answer = new { code = 42, desc = "Answer" };
            var classMock = Mock.Create<NamedTupleClass>();
            var interfaceMock = Mock.Create<INamedTupleReturns>();
            var method = typeof(INamedTupleReturns).GetMethod(nameof(INamedTupleReturns.GetAnswer));

            var classExpectation = Mock.Arrange(() => classMock.GetAnswer("class"));
            var reflectionExpectation = Mock.NonPublic.Arrange<(int, string)>(interfaceMock, method, "reflection");
            var sequence = Mock.Arrange(() => interfaceMock.GetAnswer("sequence")).Returns((1, "first"));

            AssertLegacyReturnMismatch(() => classExpectation.Returns(answer));
            AssertLegacyReturnMismatch(() => reflectionExpectation.Returns(answer));
            AssertAnonymousContinuationRejected(() => sequence.Returns(answer));
            Assert.Equal((1, "first"), interfaceMock.GetAnswer("sequence"));
            Assert.Equal((1, "first"), interfaceMock.GetAnswer("sequence"));
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldRejectRepeatedAnonymousConstantsAndAllowTypedContinuation()
        {
            var mock = Mock.Create<INamedTupleReturns>();
            var expectation = Mock.Arrange(() => mock.GetAnswer("sequence"))
                .Returns(new { code = 1, desc = "first" });

            AssertAnonymousContinuationRejected(() => expectation.Returns(new { code = 2, desc = "second" }));
            expectation.Returns((3, "typed"));

            Assert.Equal((1, "first"), mock.GetAnswer("sequence"));
            Assert.Equal((3, "typed"), mock.GetAnswer("sequence"));
        }

        private static void AssertLegacyReturnMismatch(Action setup)
        {
            var message = Assert.Throws<MockException>(setup).Message;
            Assert.True(message.StartsWith("The chained return value type", StringComparison.Ordinal));
        }

        private static void AssertAnonymousContinuationRejected(Action setup)
        {
            var message = Assert.Throws<MockException>(setup).Message;
            Assert.True(message.Contains("only configure the first return"));
            Assert.True(message.Contains("Use a typed tuple for chained or ordered returns"));
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldRejectAnonymousConstantAfterCallbackReturn()
        {
            var mock = Mock.Create<INamedTupleReturns>();
            var calls = 0;
            var expectation = Mock.Arrange(() => mock.GetAnswer("callback"))
                .Returns(new Func<(int, string)>(() => (++calls, "callback")));

            AssertAnonymousContinuationRejected(() => expectation.Returns(new { code = 42, desc = "Answer" }));
            Assert.Equal(0, calls);
            Assert.Equal((1, "callback"), mock.GetAnswer("callback"));
            Assert.Equal((2, "callback"), mock.GetAnswer("callback"));
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldRejectAnonymousConstantAfterReturnsMany()
        {
            var mock = Mock.Create<INamedTupleReturns>();
            var expectation = Mock.Arrange(() => mock.GetAnswer("many"))
                .ReturnsMany((1, "first"), (2, "second"));

            AssertAnonymousContinuationRejected(() => expectation.Returns(new { code = 42, desc = "Answer" }));
            Assert.Equal((1, "first"), mock.GetAnswer("many"));
            Assert.Equal((2, "second"), mock.GetAnswer("many"));
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldPreserveExistingTypedTupleReturns()
        {
            var mock = Mock.Create<INamedTupleReturns>();
            var named = (code: 4, desc: "named");
            var unnamed = (5, "unnamed");
            var calls = 0;

            Mock.Arrange(() => mock.GetAnswer("typed")).Returns(named);
            Mock.Arrange(() => mock.GetUnnamed()).Returns(unnamed);
            Mock.Arrange(() => mock.GetAnswer("call")).Returns(new Func<(int, string)>(() => (++calls, "callback")));
            Mock.Arrange(() => mock.GetAnswer("chain")).Returns((21, "first")).Returns((22, "second"));
            Mock.Arrange(() => mock.GetAnswer("mixed")).Returns(new { code = 31, desc = "converted" }).Returns((32, "typed"));

            Assert.Equal(named, mock.GetAnswer("typed"));
            Assert.Equal(unnamed, mock.GetUnnamed());
            Assert.Equal(0, calls);
            Assert.Equal((1, "callback"), mock.GetAnswer("call"));
            Assert.Equal((2, "callback"), mock.GetAnswer("call"));
            Assert.Equal((21, "first"), mock.GetAnswer("chain"));
            Assert.Equal((22, "second"), mock.GetAnswer("chain"));
            Assert.Equal((31, "converted"), mock.GetAnswer("mixed"));
            Assert.Equal((32, "typed"), mock.GetAnswer("mixed"));
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldPreserveObjectReturnAndLegacyMismatch()
        {
            var mock = Mock.Create<INamedTupleReturns>();
            var answer = new { code = 42, desc = "Answer" };
            Mock.Arrange(() => mock.GetObject()).Returns(answer);

            Assert.Same(answer, mock.GetObject());
            var message = Assert.Throws<MockException>(() => Mock.Arrange(() => mock.GetText()).Returns(42)).Message;
            Assert.Equal("The chained return value type 'System.Int32' is not compatible with the arranged method's return type 'System.String'", message);
        }

        public interface INamedTupleReturns
        {
            (int code, string desc) GetAnswer(string question);
            (int first, int second) GetPair();
            (int a, int b, int c, int d, int e, int f, int g) GetSeven();
            (string desc, int? code) GetNullableElements();
            (int, string) GetUnnamed();
            (int code, string) GetPartiallyNamed();
            (int code, (int a, int b) values) GetNested();
            (int code, (int a, int b)[] values) GetWrappedNested();
            (int a, int b, int c, int d, int e, int f, int g, int h) GetEight();
            (int code, string desc)? GetNullableTuple();
            Tuple<int, string> GetReferenceTuple();
            object GetObject();
            string GetText();
        }

        public class NamedAnswer
        {
            public int code => 42;
            public string desc => "fixture-payload-213";
        }

        public class NamedTupleClass
        {
            public virtual (int code, string desc) GetAnswer(string question) => (0, null);
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldHaveDifferntReturnForDifferentValues()
        {
            var iFoo = Mock.Create<IFoo>();

            Mock.Arrange(() => iFoo.Execute("x")).Returns("y");
            Mock.Arrange(() => iFoo.Execute("y")).Returns("z");

            Assert.Equal(iFoo.Execute("x"), "y");
            Assert.Equal(iFoo.Execute("y"), "z");
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldReturnDifferntValuesForDifferntArgurments()
        {
            var iFoo = Mock.Create<IFoo>();

            Mock.Arrange(() => iFoo.Execute("x")).Returns("y");
            Mock.Arrange(() => iFoo.Execute("x", "y")).Returns("z");


            Assert.Equal(iFoo.Execute("x"), "y");
            Assert.Equal(iFoo.Execute("x", "y"), "z");
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldReturnNullIfSepcified()
        {
            var iFoo = Mock.Create<IFoo>();

            Mock.Arrange(() => iFoo.Execute("x")).Returns((string)null);

            Assert.Equal(iFoo.Execute("x"), null);
        }


        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ReturnsValueFromVariable()
        {
            var value = "ack";
            var iFoo = Mock.Create<IFoo>();

            Mock.Arrange(() => iFoo.Execute(null)).Returns(value);

            Assert.Equal(iFoo.Execute(null), value);
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldReturnNullValueIfNullFunc()
        {
            var foo = Mock.Create<IFoo>();

            Mock.Arrange(() => foo.Execute("ping")).Returns((Func<string>)null).MustBeCalled();

            Assert.Null(foo.Execute("ping"));

            Mock.Assert(foo);
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldPassSameArgumentToReturns()
        {
            var iFoo = Mock.Create<IFoo>();
            Mock.Arrange(() => iFoo.Execute("x")).Returns((string s) => s);
            Assert.Equal(iFoo.Execute("x"), "x");
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldNotRequiredToDeclareArgumentWhenReturnTypeIsSame()
        {
            var iFoo = Mock.Create<IFoo>();
            Mock.Arrange(() => iFoo.Execute(Arg.AnyString)).Returns(s => s).MustBeCalled();
            iFoo.Execute(string.Empty);
            Mock.Assert(iFoo);
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldThrowWhenReturnTypeIsNotSameAsArgumentWhenPassFromReturns()
        {
            var iFoo = Mock.Create<IFoo>();
            Mock.Arrange(() => iFoo.Echo(Arg.AnyInt)).Returns(s => s);
            Assert.Throws<Exception>(() => iFoo.Echo(10));
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldPassOneArgumentToReturns()
        {
            var iFoo = Mock.Create<IFoo>();
            Mock.Arrange(() => iFoo.Execute(Arg.IsAny<string>(), Arg.IsAny<string>()))
                .Returns((string s1, string s2) => s1 + s2);
            Assert.Equal(iFoo.Execute("blah", ".."), "blah..");
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldPassTwoArgumentsToReturns()
        {
            var iFoo = Mock.Create<IFoo>();
            Mock.Arrange(() => iFoo.Execute("x", "y")).Returns((string s1, string s2) => s1 + s2);
            Assert.Equal(iFoo.Execute("x", "y"), "xy");
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldPassThreeArgumentsToReturns()
        {
            var iFoo = Mock.Create<IFoo>();
            Mock.Arrange(() => iFoo.Execute("x", "y", "z"))
                .Returns((string s1, string s2, string s3) => s1 + s2 + s3);
            Assert.Equal(iFoo.Execute("x", "y", "z"), "xyz");
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldPassFourArgumentsToReturns()
        {
            var iFoo = Mock.Create<IFoo>();
            Mock.Arrange(() => iFoo.Execute("x", "y", "z", "a"))
                .Returns((string s1, string s2, string s3, string s4) => s1 + s2 + s3 + s4);
            Assert.Equal(iFoo.Execute("x", "y", "z", "a"), "xyza");
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldReturnNullForArrayWhenSpecified()
        {
            var foo = Mock.Create<IFoo>();
            Mock.Arrange(() => foo.Children).Returns((IFoo[])null);
            Assert.Null(foo.Children);
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldIgnoreReturnValueFromLambdaPassedToDoInstead()
        {
            var foo = Mock.Create<IFoo>();
            Mock.Arrange(() => foo.Value).DoInstead(new Func<int>(() => 123));
            Assert.Equal(0, foo.Value);
        }


#if !SILVERLIGHT && !LITE_EDITION
        public interface ICollectionSource
        {
            IEnumerable<T> GetCollection<T>();
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldReturnCollection()
        {
            var mock = Mock.Create<ICollectionSource>();
            Mock.Arrange(() => mock.GetCollection<int>()).ReturnsCollection(new[] { 1, 2, 3 }.AsQueryable());
            Assert.Equal(6, mock.GetCollection<int>().Sum());
        }
#endif

#if SILVERLIGHT || PORTABLE
        public interface ICloneable
        {
            object Clone();
        }

#endif


        public interface IFoo
        {
            string Execute(string arg1, string arg2);
            string Execute(string arg1, string arg2, string arg3);
            string Execute(string arg1, string arg2, string arg3, string arg4);
            string Execute(string arg1);

            string Echo(int arg1);

            void Submit(int arg1);
            void Submit(int arg1, int arg2);
            void Submit(int arg1, int arg2, int arg3);
            void Submit(int arg1, int arg2, int arg3, int arg4);

            int Value { get; set; }

            IFoo[] Children { get; set; }
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldPassInstanceAndArgumentsToReturnsDelegate()
        {
            var mock = Mock.Create<IFoo>();
            Mock.Arrange(() => mock.Echo(Arg.AnyInt))
                .Returns((IFoo @this, int arg) => @this.Value.ToString());
            Mock.Arrange(() => mock.Value).Returns(123);

            Assert.Equal("123", mock.Echo(14));
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldReturnManyValuesAndThenThrow()
        {
            var mock = Mock.Create<IFoo>();
            Mock.Arrange(() => mock.Value).ReturnsMany(new[] { 1, 2, 3 }, AfterLastValue.ThrowAssertionFailed);

            Assert.Equal(1, mock.Value);
            Assert.Equal(2, mock.Value);
            Assert.Equal(3, mock.Value);
            Assert.Throws<AssertionException>(() => { var x = mock.Value; });
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldReturnManyValuesAndThenCycle()
        {
            var mock = Mock.Create<IFoo>();
            Mock.Arrange(() => mock.Value).ReturnsMany(new[] { 1, 2, 3 }, AfterLastValue.StartFromBeginning);

            Assert.Equal(1, mock.Value);
            Assert.Equal(2, mock.Value);
            Assert.Equal(3, mock.Value);
            Assert.Equal(1, mock.Value);
            Assert.Equal(2, mock.Value);
            Assert.Equal(3, mock.Value);
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldReturnManyValuesAndThenKeepReturningLast()
        {
            var mock = Mock.Create<IFoo>();
            Mock.Arrange(() => mock.Value).ReturnsMany(1, 2, 3);

            Assert.Equal(1, mock.Value);
            Assert.Equal(2, mock.Value);
            Assert.Equal(3, mock.Value);
            Assert.Equal(3, mock.Value);
            Assert.Equal(3, mock.Value);
            Assert.Equal(3, mock.Value);
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldReturnManyValuesWhichAreModifiedAfterArrangement()
        {
            var mock = Mock.Create<IFoo>();
            var list = new List<int> { 1, 2, 3 };

            Mock.Arrange(() => mock.Value).ReturnsMany(list, AfterLastValue.KeepReturningLastValue);

            Assert.Equal(1, mock.Value);
            Assert.Equal(2, mock.Value);
            Assert.Equal(3, mock.Value);

            list.RemoveAt(list.Count - 1);
            Assert.Equal(2, mock.Value);
            Assert.Equal(2, mock.Value);
        }

        public interface IRefReturns
        {
            object Do(ref int a);
        }

        public delegate object DoDelegate(ref int a);

        [TestMethod, TestCategory("Lite"), TestCategory("Returns"), TestCategory("OutRef")]
        public void ShouldReturnUsingCustomDelegate()
        {
            var mock = Mock.Create<IRefReturns>();
            Mock.Arrange(() => mock.Do(ref Arg.Ref(Arg.AnyInt).Value)).Returns(new DoDelegate((ref int a) => a++));

            int value = 5;
            object result = mock.Do(ref value);

            Assert.Equal(6, value);
            Assert.Equal(5, result);
        }

        [TestMethod, TestCategory("Lite"), TestCategory("Returns")]
        public void ShouldInterpretNullReturnsDelegateAsNullReturnsValue()
        {
            var test = Mock.Create<Entity>(Behavior.CallOriginal);

            Mock.Arrange(() => test.AsReference()).Returns<object>(null);
            Assert.Null(test.AsReference());

            Mock.Arrange(() => test.AsNullable()).Returns<int?>(null);
            Assert.Null(test.AsNullable());

            Assert.Throws<MockException>(() => Mock.Arrange(() => test.AsInt()).Returns<object>(null));

            Mock.Arrange(() => test.Throw()).DoInstead(null);
            test.Throw();
            //didn't throw
        }

        public class Entity
        {
            public virtual int AsInt()
            {
                return 1;
            }

            public virtual object AsReference()
            {
                return new object();
            }

            public virtual int? AsNullable()
            {
                return 1;
            }

            public virtual void Throw()
            {
                throw new Exception();
            }
        }
    }
}
