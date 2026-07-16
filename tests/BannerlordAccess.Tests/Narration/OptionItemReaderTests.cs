using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Fakes.GameOptions;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    public class OptionItemReaderTests
    {
        private readonly LogService _log = new LogService(new FakeLogSink());

        [Fact]
        public void Boolean_Describe_ReportsToggleAndOnOff()
        {
            var item = new BooleanOptionDataVM { Name = "Show Blood", OptionValueAsBoolean = true };
            Assert.Equal("toggle", OptionItemReader.DescribeType(item, _log));
            Assert.Equal("on", OptionItemReader.DescribeValue(item, _log));
            item.OptionValueAsBoolean = false;
            Assert.Equal("off", OptionItemReader.DescribeValue(item, _log));
        }

        [Fact]
        public void Boolean_Adjust_TogglesEitherDirection_AndReturnsNewValue()
        {
            var item = new BooleanOptionDataVM { OptionValueAsBoolean = false };
            Assert.Equal("on", OptionItemReader.Adjust(item, +1, _log));
            Assert.Equal("off", OptionItemReader.Adjust(item, -1, _log));
            Assert.False(item.OptionValueAsBoolean);
        }

        [Fact]
        public void Numeric_Describe_UsesTheGamesOwnValueString()
        {
            var item = new NumericOptionDataVM { OptionValue = 65f, Min = 0, Max = 100, IsDiscrete = true };
            Assert.Equal("slider", OptionItemReader.DescribeType(item, _log));
            Assert.Equal("65", OptionItemReader.DescribeValue(item, _log));
        }

        [Fact]
        public void Numeric_Adjust_Discrete_StepsByIntervalAndClamps()
        {
            var item = new NumericOptionDataVM
            {
                OptionValue = 98f, Min = 0, Max = 100, IsDiscrete = true, DiscreteIncrementInterval = 5,
            };
            Assert.Equal("100", OptionItemReader.Adjust(item, +1, _log)); // 98+5 clamped to 100
            Assert.Equal("95", OptionItemReader.Adjust(item, -1, _log));
        }

        [Fact]
        public void Numeric_Adjust_Continuous_StepsByTenthOfRange()
        {
            var item = new NumericOptionDataVM { OptionValue = 0.5f, Min = 0f, Max = 1f, IsDiscrete = false };
            OptionItemReader.Adjust(item, +1, _log);
            Assert.Equal(0.6f, item.OptionValue, precision: 3);
        }

        [Fact]
        public void Selector_Describe_ReportsCurrentChoiceAndPosition()
        {
            var item = new StringOptionDataVM();
            item.Selector.ItemList.Add(new FakeSelectorItem("Low"));
            item.Selector.ItemList.Add(new FakeSelectorItem("High"));
            item.Selector.SelectedIndex = 1;
            Assert.Equal("selector", OptionItemReader.DescribeType(item, _log));
            Assert.Equal("High, 2 of 2", OptionItemReader.DescribeValue(item, _log));
        }

        [Fact]
        public void Selector_Adjust_DrivesTheGamesOwnNextPreviousMethods()
        {
            var item = new StringOptionDataVM();
            item.Selector.ItemList.Add(new FakeSelectorItem("Low"));
            item.Selector.ItemList.Add(new FakeSelectorItem("Medium"));
            item.Selector.ItemList.Add(new FakeSelectorItem("High"));
            item.Selector.SelectedIndex = 0;

            Assert.Equal("Medium, 2 of 3", OptionItemReader.Adjust(item, +1, _log));
            Assert.Equal("Low, 1 of 3", OptionItemReader.Adjust(item, -1, _log));
        }

        [Fact]
        public void Action_Describe_ReportsButton_AndIsNotAdjustable()
        {
            var item = new ActionOptionDataVM { Name = "Reset Tutorials", ActionName = "Reset" };
            Assert.Equal("button", OptionItemReader.DescribeType(item, _log));
            Assert.Null(OptionItemReader.Adjust(item, +1, _log));
        }

        [Fact]
        public void Action_Activate_InvokesPrivateExecuteAction()
        {
            var item = new ActionOptionDataVM();
            Assert.True(OptionItemReader.Activate(item, _log));
            Assert.Equal(1, item.Executions);
        }

        [Fact]
        public void Boolean_Activate_TogglesLikeEnter()
        {
            var item = new BooleanOptionDataVM { OptionValueAsBoolean = false };
            Assert.True(OptionItemReader.Activate(item, _log));
            Assert.True(item.OptionValueAsBoolean);
        }

        [Fact]
        public void UnknownType_DescribesEmpty_AdjustReturnsNull_ActivateFalse()
        {
            var item = new object();
            Assert.Equal(string.Empty, OptionItemReader.DescribeType(item, _log));
            Assert.Equal(string.Empty, OptionItemReader.DescribeValue(item, _log));
            Assert.Null(OptionItemReader.Adjust(item, +1, _log));
            Assert.False(OptionItemReader.Activate(item, _log));
        }
    }
}
