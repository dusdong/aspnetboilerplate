using System;
using System.Threading.Tasks;
using Abp.BackgroundJobs;
using Shouldly;
using Xunit;

namespace Abp.Tests.BackgroundJobs
{
    public class InMemoryBackgroundJobStore_Tests: TestBaseWithLocalIocManager
    {
        private readonly InMemoryBackgroundJobStore _store;
        
        public InMemoryBackgroundJobStore_Tests()
        {
            _store = new InMemoryBackgroundJobStore();
        }

        [Fact]
        public async Task Test_All()
        {
            var jobInfo = new BackgroundJobInfo
            {
                JobType = "TestType",
                JobArgs = "{}",
                // 并行测试可能在插入和查询之间切换本地时间与 UTC，固定过去的日期确保作业已到期。
                NextTryTime = new DateTime(2000, 1, 1)
            };
            
            await _store.InsertAsync(jobInfo);
            (await _store.GetWaitingJobsAsync(BackgroundJobConfiguration.DefaultMaxWaitingJobToProcessPerPeriod)).Count.ShouldBe(1);

            var jobInfoFromStore = await _store.GetAsync(1);
            jobInfoFromStore.ShouldNotBeNull();
            jobInfoFromStore.JobType.ShouldBeSameAs(jobInfo.JobType);
            jobInfoFromStore.JobArgs.ShouldBeSameAs(jobInfo.JobArgs);

            await _store.DeleteAsync(jobInfo);
            (await _store.GetWaitingJobsAsync(BackgroundJobConfiguration.DefaultMaxWaitingJobToProcessPerPeriod)).Count.ShouldBe(0);
        }

        [Fact]
        public async Task GetWaitingJobsAsync_Should_Exclude_Future_Jobs()
        {
            await _store.InsertAsync(new BackgroundJobInfo
            {
                JobType = "TestType",
                JobArgs = "{}",
                NextTryTime = new DateTime(2100, 1, 1)
            });

            (await _store.GetWaitingJobsAsync(BackgroundJobConfiguration.DefaultMaxWaitingJobToProcessPerPeriod)).ShouldBeEmpty();
        }
    }
}
