using AnakinsQoL.Internal;
using Terraria.UI;

namespace EquipmentVanitySwitch.Common.UI;

public sealed class IntegerPrecisionElement : NativeIntegerPrecisionElement
{
    protected override UIElement CreateStepButton(bool plus) => new StepButton(plus);
}
