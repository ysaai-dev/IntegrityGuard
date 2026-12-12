using IntegrityGuard.Application.Interfaces;
namespace IntegrityGuard.Infrastructure.Services;
public enum AiRepairStep { AttachCode, RefreshCode, RepairContext, Explain, Propose, Revise, Review, ChooseChecks, Test, Results, Apply, Rescan, Findings }
public sealed record AiRepairNext(AiRepairStep Step,string Label,string Help);
public static class AiRepairWorkflow
{
    public static AiRepairNext Next(bool hasCode,bool stale,bool explained,AiCodeProposalReview? proposal,bool revisionNeeded,bool reviewed,bool hasChecks,bool hasResults,bool resultsReviewed,bool needsContext=false,bool advancedValidation=false,bool applied=false,bool rescanned=false)
    {
        if(applied && rescanned)return new(AiRepairStep.Findings,"View findings","Review the refreshed findings and fix history. Unrun checks remain unverified.");
        if(applied)return new(AiRepairStep.Rescan,"5. Rescan finding…","Run the finding's existing Verify fix check against current files. A clean scanner result does not prove application behavior or overall security.");
        if(stale)return new(AiRepairStep.RefreshCode,"Update attached code…","The attached file needs refreshing. Review the latest snapshot before continuing.");
        if(!hasCode)return new(AiRepairStep.AttachCode,"Include current code…","A repair needs the current code. Use Ask yAI from a local finding to review and attach its code.");
        if(hasResults && !resultsReviewed)return new(AiRepairStep.Results,advancedValidation?"6. Review results":"3. Review checks…","See which checks passed, failed or did not run. A scanner result alone does not prove a secure, behavior-preserving fix.");
        if(revisionNeeded || proposal?.NeedsCompletion==true || proposal?.ValidationChecks.Any(c=>c.Status==AiCodeCheckStatus.Failed)==true)
            return new(AiRepairStep.Revise,"Revise proposed fix…","Next: Revise this fix (one Fast model request with the recorded reason), or Add repair context if Behavior to preserve / related code is missing. Manual edit + Verify fix remains available in Vulnerabilities. Revised code needs fresh checks.");
        if(needsContext)return new(AiRepairStep.RepairContext,"Add missing repair context…","Next: Add repair context → Behavior to preserve (or Related code), then Propose again. IntegrityGuard will not guess merge schemas or missing APIs. No files are changed.");
        if(proposal==null && !advancedValidation)return new(AiRepairStep.Propose,"1. Propose a fix","Propose tries a reviewed pattern first. If none matches, it sends one Fast local-model request. Reviewed patterns work without Ollama; unmatched Propose needs a selected model. No files change until you Apply.");
        if(proposal==null)return explained?new(AiRepairStep.Propose,"2. Propose a fix","Propose tries a reviewed pattern first; unmatched shapes use one Fast local-model request. Review the result before testing. No files change until you Apply.")
            :new(AiRepairStep.Explain,"1. Explain finding","Start with an explanation of the selected finding, affected code and recorded recommendation.");
        if(!reviewed)return new(AiRepairStep.Review,advancedValidation?"3. Review proposed fix…":"2. Review proposed fix…","Compare original and proposed code, then Continue to review checks. Applying requires a separate confirmation and backup.");
        if(!advancedValidation)
        {
            if(hasChecks && !hasResults)return new(AiRepairStep.Test,"3. Check proposed fix…","Review and confirm the saved project checks before running them on temporary copies. Failed checks block Apply.");
            if(!resultsReviewed)return new(AiRepairStep.Results,"3. Review checks…","Review passed, failed and unrun checks before applying. Choose checks to configure available tools; unrun checks remain unverified.");
            return new(AiRepairStep.Apply,"4. Apply proposed fix…","Confirm the exact change after reviewing its check status. A backup and changed-file check are required. Unrun checks are not passes.");
        }
        if(hasResults)return new(AiRepairStep.Apply,"Apply reviewed fix…","Review the scope and any missing checks, then confirm the change. A backup and whole-file freshness check are required; no file has been patched yet.");
        return hasChecks?new(AiRepairStep.Test,"5. Test proposed fix…","Review and confirm checks before running them on temporary project copies.")
            :new(AiRepairStep.ChooseChecks,"4. Choose checks…","Use available checks and the reporting scanner where supported. Missing tools or tests remain clearly identified.");
    }
}
