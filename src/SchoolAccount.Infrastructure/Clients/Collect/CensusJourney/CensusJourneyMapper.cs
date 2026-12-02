using SchoolAccount.Application.Features.Collect.GetCensusJourney.Responses;
using SchoolAccount.SharedKernel.Authentication;

namespace SchoolAccount.Infrastructure.Clients.Collect.CensusJourney;

public static class CensusJourneyMapper
{
    public static GetCensusJourneyApiRequest ToApiRequest(
        string id,
        string emailAddress,
        IReadOnlyList<Organisation> organisations
    )
    {
        return new GetCensusJourneyApiRequest
        {
            Id = id,
            Email = emailAddress,
            Organisations = organisations,
        };
    }

    public static GetCensusJourneyContentResponse ToResponse(GetCensusJourneyApiResponse content)
    {
        return new GetCensusJourneyContentResponse
        {
            Title = content.Title,
            Caption = content.Caption,
            Overview = content.Overview,
            Status = content.Status.Label,
            ImportantDates = content
                .ImportantDates.Select(importantDate => new ImportantDate
                {
                    Label = importantDate.Label,
                    Date = importantDate.Date,
                })
                .ToList(),
            UnderstandStatuses = content
                .UnderstandStatuses.Select(understandStatus => new UnderstandStatus
                {
                    Name = understandStatus.Name,
                    Description = understandStatus.Description,
                })
                .ToList(),
            SupportService = new SupportService
            {
                Title = content.SupportService.Title,
                Description = content.SupportService.Description,
                Url = content.SupportService.Url,
            },
            StepByStep =
            [
                new StepByStep
                {
                    Title = "Check the census dates",
                    Body = """
                        <p>There are two important dates to know.</p>
                        <p>‘Census date’ is the date that your census return describes. Your return should reflect your school as it was on this day.</p>
                        <p>‘Return date’ is the deadline for submitting your return. If your school is part of a trust or maintained by a local authority (LA), they may set an earlier deadline. They will confirm this with you.</p>
                        """,
                },
                new StepByStep
                {
                    Title = "Prepare the data in your MIS",
                    Body = """
                        <p>Data for the census is prepared and checked in your school’s MIS, not in COLLECT. COLLECT is only used to submit the return and fix any errors.</p>
                        <p>There is <a href="https://www.gov.uk/guidance/complete-the-school-census/data-items-2026-to-2027" data-ai-id="journey.step-by-step.link.data-items">guidance on data items</a> covering everything the census collects. Your MIS supplier’s guidance will tell you where to record this data.</p>
                        <p>Start preparing the data well before census day. You may need information from several people in your school, including your:</p>
                        <ul>
                         <li>headteacher</li>
                         <li>special educational needs coordinator</li>
                         <li>staff responsible for catering and free school meals</li>
                        </ul>
                        """,
                },
                new StepByStep
                {
                    Status = new StepByStepStatus { Label = "Available 3 September 2026" },
                    Title = "Test your data before you submit it",
                    Body = """
                        <p>COLLECT runs a “familiarisation period”, usually beginning 4 weeks before the census opens. During this time you can upload your census return file in advance, see any errors or queries it raises. Your school’s census contact will be emailed when this is available.</p>
                        <p>Export the census return file from your MIS, upload it to COLLECT, and see what issues it identifies. Fix any problems in your MIS and generate a new return. You can do this as many times as you need until your return is error-free.</p>
                        <p><a href="#step-5" data-ai-id="journey.step-by-step.link.step-5">See step 5 for guidance on resolving errors and queries</a>.</p>
                        """,
                },
                new StepByStep
                {
                    Title = "Generate your return and get headteacher sign-off",
                    Body = """
                        <p>When you’re confident that your census data is free of errors, generate the final return from your MIS.</p>
                        <p>Your headteacher must check and authorise the return before you submit it. Make sure they have seen it, because submitting the return confirms that they have authorised it.</p>
                        """,
                },
                new StepByStep
                {
                    Status = new StepByStepStatus { Label = "Available 1 October 2026" },
                    Title = "Submit your return",
                    Body = """
                        <p>Upload your return to COLLECT. You will be told whether there are any errors or queries.</p>
                        <p>'Errors' must be fixed before you can submit. Correct them in your MIS, export a new return and upload it again.</p>
                        <p>'Queries' flag data that looks unusual. You must either correct them in your MIS, or explain why the data is correct by adding an explanation note in COLLECT.</p>
                        <p>Notes for queries must give a detailed reason. Notes like ‘confirmed’ or ‘data is correct’ won’t be accepted for most queries, and will delay DfE approving your return.</p>
                        <p>See guidance on:</p>
                        <ul>
                         <li><a rel="noreferrer noopener" target="_blank" href="https://www.gov.uk/guidance/complete-the-school-census/check-your-data#viewing-your-errors-and-queries" data-ai-id="journey.step-by-step.link.view-errors-and-queries">viewing your errors and queries (opens in new tab)</a></li>
                         <li><a rel="noreferrer noopener" target="_blank" href="https://www.gov.uk/guidance/complete-the-school-census/check-your-data#adding-explanation-notes-for-queries" data-ai-id="journey.step-by-step.link.add-explanation-notes">adding explanation notes for queries (opens in new tab)</a></li>
                         <li><a href="https://assets.publishing.service.gov.uk/media/5cd5822840f0b6604efa74e2/School_Census_Notepad_entries_2025_26_v.1.1.xlsx" data-ai-id="journey.step-by-step.link.collect-queries-spreadsheet">COLLECT queries and the explanatory notes DfE accepts (Excel sheet, 49KB)</a></li>
                        </ul>
                        <p>Once you have addressed any errors and queries, you can submit your return.</p>
                        """,
                },
                new StepByStep
                {
                    Title = "Wait for DfE to check and authorise your return",
                    Body = """
                        <p>Once you have submitted your return, DfE will check and authorise it. This is the final confirmation that your return is complete.</p>
                        <p>You will be notified by email when your return is authorised. Until then, you do not need to do anything unless we contact you about a problem.</p>
                        <p>If a local authority or multi-academy trust approves your return on your behalf, they will check and approve it before sending it to DfE.</p>
                        """,
                },
            ],
            CallToAction = new CallToAction
            {
                Url = content.CallToAction.Url,
                Label = content.CallToAction.Label,
            },
        };
    }
}
