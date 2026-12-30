using System.ComponentModel;
using Microsoft.SemanticKernel;

public class EmployeePlugin
{
    [KernelFunction("get_employee_details")]
    [Description("एखाद्या कर्मचाऱ्याचा पगार आणि विभाग (Department) तपासण्यासाठी हे टूल वापरा.")]
    public string GetEmployeeDetails(
        [Description("कर्मचाऱ्याचा आयडी (उदा. 101)")] int employeeId)
    {
        // इथे तुम्ही तुमच्या SQL डेटाबेसचा कोड लिहू शकता
        if (employeeId == 101)
            return "नाव: राहुल, विभाग: IT, पगार: ₹85,000";

        return "कर्मचारी सापडला नाही.";
    }
}
